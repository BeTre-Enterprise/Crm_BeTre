namespace BeTre.Leads.Application.Common.Errors;

public sealed record ApiError(
    int status,
    string message,
    string? code = null,
    string? propertyName = null,
    string? requestId = null,
    string? traceId = null,
    ApiValidationError[]? errors = null
);
