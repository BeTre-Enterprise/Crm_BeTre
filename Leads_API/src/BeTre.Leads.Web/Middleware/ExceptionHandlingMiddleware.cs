using System.Net.Mime;
using System.Text.Json;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.UseCases.CreateLead;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Web.Common;
using FluentValidation;

namespace BeTre.Leads.Web.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IWebHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IWebHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogWarning(ex, "Resposta já iniciada; não foi possível aplicar o padrão de erro.");
                throw;
            }

            var requestId = context.GetRequestId();
            var traceId = context.TraceIdentifier;

            var (status, error) = MapException(ex, context, requestId, traceId);

            if (status >= 500)
            {
                _logger.LogError(ex, "Erro não tratado. RequestId={RequestId} TraceId={TraceId}", requestId, traceId);
            }
            else
            {
                _logger.LogInformation(ex, "Erro tratado. Status={Status} RequestId={RequestId}", status, requestId);
            }

            context.Response.Headers.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = MediaTypeNames.Application.Json;

            await context.Response.WriteAsJsonAsync(error, JsonOptions);
        }
    }

    private (int status, ApiError error) MapException(
        Exception ex,
        HttpContext context,
        string? requestId,
        string? traceId)
    {
        if (ex is ValidationException vex)
        {
            var errors = vex.Errors
                .Select(e => new ApiValidationError(e.PropertyName, e.ErrorMessage))
                .ToArray();
            var message = errors.Length > 0 ? "Validation failed" : vex.Message;

            return (StatusCodes.Status400BadRequest,
                new ApiError(
                    status: 400,
                    message: string.IsNullOrWhiteSpace(message) ? "Validation failed" : message,
                    code: "validation_error",
                    requestId: requestId,
                    traceId: traceId,
                    errors: errors));
        }

        if (ex is DomainException dex)
        {
            return (StatusCodes.Status400BadRequest, DomainExceptionMapper.ToApiError(dex, requestId, traceId));
        }

        if (ex is ConflictException cex)
        {
            return (StatusCodes.Status409Conflict,
                new ApiError(
                    status: 409,
                    message: cex.Message,
                    code: cex.Code,
                    requestId: requestId,
                    traceId: traceId));
        }

        if (ex is CaptchaValidationException)
        {
            return (StatusCodes.Status401Unauthorized,
                new ApiError(
                    status: 401,
                    message: "Captcha validation failed",
                    code: "captcha_invalid",
                    requestId: requestId,
                    traceId: traceId));
        }

        if (ex is UnauthorizedAccessException)
        {
            var status = context.User?.Identity?.IsAuthenticated == true
                ? StatusCodes.Status403Forbidden
                : StatusCodes.Status401Unauthorized;

            return (status,
                new ApiError(
                    status: status,
                    message: status == 403 ? "Forbidden" : "Unauthorized",
                    code: "auth_error",
                    requestId: requestId,
                    traceId: traceId));
        }

        if (ex is BadHttpRequestException bhrex)
        {
            return (StatusCodes.Status400BadRequest,
                new ApiError(
                    status: 400,
                    message: bhrex.Message,
                    code: "bad_request",
                    requestId: requestId,
                    traceId: traceId));
        }

        var msg = _env.IsDevelopment()
            ? ex.Message
            : "An unexpected error occurred.";

        return (StatusCodes.Status500InternalServerError,
            new ApiError(
                status: 500,
                message: msg,
                code: "internal_error",
                requestId: requestId,
                traceId: traceId));
    }
}
