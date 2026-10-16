using BeTre.Leads.Domain.Leads;

namespace BeTre.Leads.Application.Modules.Leads.Dtos;

public sealed record LeadScoreComponentDto(
    string Component,
    int Points,
    int MaxPoints,
    string Reason);

public sealed record LeadScoreExplanation(
    Guid LeadId,
    int Total,
    int MaxTotal,
    int Version,
    DateTime? CalculatedAt,
    IReadOnlyList<LeadScoreComponentDto> Components);

public sealed record LeadPriorityRequest(LeadPriority priority);

public sealed record LeadRescoreResult(int Rescored, int Remaining, int Version);
