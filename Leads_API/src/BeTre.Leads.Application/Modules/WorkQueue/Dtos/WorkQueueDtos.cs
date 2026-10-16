namespace BeTre.Leads.Application.Modules.WorkQueue.Dtos;

public enum WorkQueueItemType
{

    OverdueActivity = 0,

    ActivityDueToday = 1,

    UntriagedLead = 2,

    StalledOpportunity = 3,

    OpportunityWithoutNextStep = 4,

    OpportunityCloseDateOverdue = 5,

    ExpiredProposal = 6,

    ExpiringProposal = 7
}

public enum WorkQueueSeverity
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum WorkQueueEntityKind
{
    Activity = 0,
    Lead = 1,
    Opportunity = 2,
    Proposal = 3
}

public sealed record WorkQueueRequest(
    int page = 1,
    int pageSize = 20,
    WorkQueueItemType? type = null,
    WorkQueueSeverity? minSeverity = null,
    Guid? ownerId = null,
    string? timeZone = null);

public sealed record WorkQueueTypeCountDto(WorkQueueItemType type, int count);

public sealed record WorkQueueItemDto(

    string Id,

    WorkQueueItemType Type,
    WorkQueueSeverity Severity,

    int Rank,

    string Reason,

    string Title,
    WorkQueueEntityKind EntityKind,
    Guid EntityId,

    string ActionUrl,

    Guid? CompanyId = null,
    string? CompanyName = null,
    Guid? ContactId = null,
    string? ContactName = null,
    Guid? OpportunityId = null,
    string? OpportunityTitle = null,
    Guid? LeadId = null,
    string? LeadName = null,

    DateTime? DueAt = null,

    int? OverdueDays = null,

    int? AgeDays = null);

public sealed record WorkQueueResponse(
    IReadOnlyList<WorkQueueItemDto> Items,

    int Total,

    int Page,
    int PageSize,
    DateTime GeneratedAtUtc,
    Guid OwnerId,

    IReadOnlyList<WorkQueueTypeCountDto> CountsByType,

    bool IsTruncated);
