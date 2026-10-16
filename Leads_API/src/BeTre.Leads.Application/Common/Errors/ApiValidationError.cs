namespace BeTre.Leads.Application.Common.Errors;

public sealed record ApiValidationError(
    string field,
    string error
);
