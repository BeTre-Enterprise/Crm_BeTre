using BeTre.Leads.Application.Modules.Opportunities.Terms;

namespace BeTre.Leads.Application.Modules.Overview.Dtos;

public sealed record OverviewPersonDto(Guid Id, string Name, string? Email);

public sealed record OverviewContactDto(
    Guid Id,
    string Name,
    string? Title,
    string? Email,
    string? Phone,
    bool IsPrimary,
    Guid? OwnerUserId);

public sealed record OverviewOpportunityDto(
    Guid Id,
    string Title,
    string Status,
    Guid StageId,
    string? StageName,
    decimal? ExpectedValue,
    decimal? Probability,
    DateTime? ExpectedCloseDate,
    Guid? OwnerUserId,
    DateTime CreatedAt);

public sealed record OverviewActivityDto(
    Guid Id,
    string Type,
    string Subject,
    string Status,
    DateTime? DueAt,
    Guid? OwnerUserId);

public sealed record OverviewLeadDto(
    Guid Id,
    string Name,
    string? Email,
    string Status,
    DateTime CreatedAt,
    DateTime? QualifiedAt);

public sealed record OverviewEstimateDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    string Status,
    decimal FinalPrice,
    string Currency,
    DateTime CreatedAt);

public sealed record OverviewProposalDto(
    Guid Id,
    Guid OpportunityId,
    int Version,
    string Status,
    decimal FinalPrice,
    string Currency,
    DateTime? SentAt,
    DateTime? AcceptedAt,
    DateTime CreatedAt);

public sealed record CompanyMetricsDto(
    int ContactCount,
    int OpenOpportunityCount,
    decimal OpenOpportunityValue,
    int WonOpportunityCount,
    decimal WonOpportunityValue,
    int LostOpportunityCount,
    int OpenActivityCount,
    int OverdueActivityCount,
    int NoteCount,
    int AttachmentCount,

    DateTime? LastInteractionAt,

    DateTime? NextActivityAt);

public sealed record CompanyOverviewDto(
    Guid Id,
    string Name,
    string? TradeName,
    string? Cnpj,
    string? Website,
    string? Industry,
    string? SizeRange,
    string? Notes,
    bool IsArchived,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    OverviewPersonDto? Owner,
    CompanyMetricsDto Metrics,
    IReadOnlyCollection<OverviewContactDto> Contacts,
    IReadOnlyCollection<OverviewOpportunityDto> OpenOpportunities,
    IReadOnlyCollection<OverviewOpportunityDto> ClosedOpportunities,
    IReadOnlyCollection<OverviewActivityDto> UpcomingActivities,
    IReadOnlyCollection<OverviewLeadDto> Leads,
    IReadOnlyCollection<OverviewEstimateDto> RecentEstimates,
    IReadOnlyCollection<OverviewProposalDto> RecentProposals);

public sealed record ContactMetricsDto(
    int OpenOpportunityCount,
    decimal OpenOpportunityValue,
    int WonOpportunityCount,
    int OpenActivityCount,
    int OverdueActivityCount,
    int NoteCount,
    int AttachmentCount,
    DateTime? LastInteractionAt,
    DateTime? NextActivityAt);

public sealed record ContactCompanyDto(Guid Id, string Name, string? TradeName, bool IsArchived);

public sealed record ContactOverviewDto(
    Guid Id,
    string Name,
    string? Title,
    string? Email,
    string? Phone,
    string? WhatsApp,
    bool IsPrimary,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    ContactCompanyDto Company,
    OverviewPersonDto? Owner,
    ContactMetricsDto Metrics,
    IReadOnlyCollection<OverviewOpportunityDto> OpenOpportunities,
    IReadOnlyCollection<OverviewOpportunityDto> ClosedOpportunities,
    IReadOnlyCollection<OverviewActivityDto> UpcomingActivities,
    IReadOnlyCollection<OverviewLeadDto> Leads);

public sealed record OpportunityStageStepDto(
    Guid Id,
    Guid? FromStageId,
    string? FromStageName,
    Guid ToStageId,
    string? ToStageName,
    string? Reason,
    Guid? ChangedByUserId,
    DateTime ChangedAt,

    int DaysInStage);

public sealed record OpportunityMetricsDto(
    int OpenActivityCount,
    int OverdueActivityCount,
    int EstimateCount,
    int ProposalCount,
    int NoteCount,
    int AttachmentCount,
    DateTime? LastInteractionAt,
    DateTime? NextActivityAt,

    int DaysInCurrentStage,

    int AgeInDays,

    int StakeholderCount,

    int? DaysSinceLastActivity,

    int? StageAttentionDays,

    bool IsStalled,

    bool HasNoNextStep,

    bool IsCloseDateOverdue);

public sealed record OpportunityCompanyDto(Guid Id, string Name, string? TradeName, bool IsArchived);

public sealed record OpportunityOverviewDto(
    Guid Id,
    string Title,
    string Status,
    Guid StageId,
    string? StageName,
    Guid? CategoryId,
    string? CategoryName,
    Guid? SourceId,
    string? SourceName,
    decimal? ExpectedValue,
    string RevenueRecurrence,
    decimal? Probability,

    decimal? WeightedValue,

    DateTime? ExpectedCloseDate,
    DateTime? WonAt,
    DateTime? LostAt,
    string? LostReason,
    Guid? LossReasonId,
    string? LossReasonName,

    DateTime CreatedAt,
    DateTime? UpdatedAt,
    OpportunityCompanyDto Company,
    OverviewContactDto? PrimaryContact,
    OverviewPersonDto? Owner,
    OpportunityMetricsDto Metrics,
    IReadOnlyCollection<OverviewContactDto> InvolvedContacts,
    IReadOnlyCollection<OverviewActivityDto> UpcomingActivities,
    IReadOnlyCollection<OverviewEstimateDto> Estimates,
    IReadOnlyCollection<OverviewProposalDto> Proposals,
    IReadOnlyCollection<OpportunityStageStepDto> StageHistory,
    IReadOnlyCollection<OverviewLeadDto> Leads,

    IReadOnlyCollection<OpportunityTermDto> Terms,

    OpportunityCommercialSummaryDto CommercialSummary);
