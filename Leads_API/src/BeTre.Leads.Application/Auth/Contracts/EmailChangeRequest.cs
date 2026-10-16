namespace BeTre.Leads.Application.Auth.Contracts;

public sealed record EmailChangeRequest(string RequestedEmail, string? Reason);
