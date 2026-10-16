using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Application.Common.Errors;

public static class DomainExceptionMapper
{
    public static ApiError ToApiError(
        DomainException ex,
        string? requestId,
        string? traceId)
    {
        var code = ex.Code?.ToString();
        var property = string.IsNullOrWhiteSpace(ex.PropertyName) ? null : ex.PropertyName;

        return new ApiError(
            status: 400,
            message: ex.Message,
            code: code,
            propertyName: property,
            requestId: requestId,
            traceId: traceId);
    }
}
