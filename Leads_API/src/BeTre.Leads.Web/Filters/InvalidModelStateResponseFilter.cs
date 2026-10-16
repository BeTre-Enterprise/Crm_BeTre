using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Web.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BeTre.Leads.Web.Filters;

public sealed class InvalidModelStateResponseFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
            return;

        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                new ApiValidationError(entry.Key, string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? "Invalid request value."
                    : error.ErrorMessage)))
            .ToArray();

        context.Result = new BadRequestObjectResult(new ApiError(
            status: StatusCodes.Status400BadRequest,
            message: "Validation failed",
            code: "validation_error",
            requestId: context.HttpContext.GetRequestId(),
            traceId: context.HttpContext.TraceIdentifier,
            errors: errors));
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
