namespace BeTre.Leads.Application.Modules.Timeline.Dtos;

public sealed record TimelineQueryRequest(
    string entityType = "",
    Guid entityId = default,
    string? eventType = null,
    string? channel = null,
    DateTime? from = null,
    DateTime? to = null,
    bool includeRelated = true,
    int page = 1,
    int pageSize = 20);

public sealed record OpportunityTimelineEventCreateRequest(
    string type,
    string title,
    string? description = null,
    DateTime? occurredAt = null,
    string? channel = null,
    Guid? attachmentId = null,
    IReadOnlyDictionary<string, string?>? metadata = null);

public sealed record OpportunityTimelineEventDto(
    Guid Id,
    Guid OpportunityId,
    string Type,
    string Title,
    string? Description,
    DateTime OccurredAt,
    Guid AuthorUserId,
    string? AuthorName,
    string? AuthorEmail,
    string? Channel,
    Guid? AttachmentId,
    IReadOnlyDictionary<string, string?>? Metadata,
    DateTime CreatedAt);

public sealed record TimelineAppendRequest(
    string SubjectType,
    Guid SubjectId,
    string Type,
    string Title,
    string? Summary = null,
    DateTime? OccurredAt = null,
    Guid? ActorUserId = null,
    string? Channel = null,
    Guid? LeadId = null,
    Guid? CompanyId = null,
    Guid? ContactId = null,
    Guid? OpportunityId = null,
    Guid? AttachmentId = null,
    IReadOnlyDictionary<string, string?>? Metadata = null,
    bool IsSensitive = false,

    string? SourceEventId = null);

public sealed record TimelineItem(
    Guid id,
    DateTime occurredAt,
    string eventType,
    string title,
    string? description,
    Guid? actorUserId,
    string? actorName,
    string? actorEmail,
    string entityType,
    Guid entityId,
    string? channel,
    Guid? attachmentId,
    IReadOnlyDictionary<string, string?>? metadata,
    bool isSensitive);
