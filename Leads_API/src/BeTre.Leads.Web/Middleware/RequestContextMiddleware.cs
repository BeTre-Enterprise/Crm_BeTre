using BeTre.Leads.Web.Common;
using Serilog.Context;

namespace BeTre.Leads.Web.Middleware;

public sealed class RequestContextMiddleware
{
    public const string HeaderName = "X-Request-Id";
    public const string HttpContextItemKey = "X-Request-Id";

    private readonly RequestDelegate _next;

    public RequestContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = GetOrCreateRequestId(context);

        context.Items[HttpContextItemKey] = requestId;

        context.Response.OnStarting(() =>
        {
            if (!context.Response.Headers.ContainsKey(HeaderName))
            {
                context.Response.Headers[HeaderName] = requestId;
            }
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("XRequestId", requestId))
        using (LogContext.PushProperty("TraceId", context.TraceIdentifier))
        {
            await _next(context);
        }
    }

    private static string GetOrCreateRequestId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var rid)
            && RequestLogSanitizer.IsAcceptableRequestId(rid.ToString()))
        {
            return rid.ToString();
        }

        return Guid.NewGuid().ToString();
    }
}
