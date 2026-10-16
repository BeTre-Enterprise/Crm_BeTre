using BeTre.Leads.Domain.Opportunities.Terms;

namespace BeTre.Leads.Application.Modules.Opportunities.Terms;

public sealed record OpportunityTermDto(
    Guid Id,
    Guid OpportunityId,
    string Label,
    OpportunityTermNature Nature,
    decimal? Amount,
    string? Currency,
    OpportunityTermFrequency? Frequency,
    int? IntervalMonths,
    int? PeriodInMonths,
    DateOnly? StartDate,
    DateOnly? EndDate,
    int? CycleCount,
    bool IsIndefinite,
    OpportunityTermCounterpart? Counterpart,
    string? Description,
    int SortOrder,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record OpportunityTermUpsertRequest(
    string label,
    OpportunityTermNature nature,
    decimal? amount = null,
    string? currency = null,
    OpportunityTermFrequency? frequency = null,
    int? intervalMonths = null,
    DateOnly? startDate = null,
    DateOnly? endDate = null,
    int? cycleCount = null,
    bool isIndefinite = false,
    OpportunityTermCounterpart? counterpart = null,
    string? description = null,
    int sortOrder = 0);
