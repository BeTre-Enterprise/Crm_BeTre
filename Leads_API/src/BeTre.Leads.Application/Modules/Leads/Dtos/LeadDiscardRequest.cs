namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadDiscardRequest(Guid disqualificationReasonId, string? reason);
