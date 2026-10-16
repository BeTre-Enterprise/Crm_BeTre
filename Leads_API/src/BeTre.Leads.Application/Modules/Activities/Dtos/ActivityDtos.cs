using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Domain.Activities;

namespace BeTre.Leads.Application.Modules.Activities.Dtos;

public enum ActivityDateScope
{
    Any = 0,
    Today = 1,
    Overdue = 2,
    Upcoming = 3
}

public sealed record ActivityListRequest(
    int page = 1,
    int pageSize = 20,
    ActivityType? type = null,
    ActivityStatus? status = null,
    ActivityPriority? priority = null,
    ActivityOutcome? outcome = null,
    Guid? ownerId = null,
    Guid? companyId = null,
    Guid? contactId = null,
    Guid? opportunityId = null,
    Guid? leadId = null,
    DateTime? from = null,
    DateTime? to = null,

    bool overdue = false,

    ActivityDateScope scope = ActivityDateScope.Any,
    string? timeZone = null,
    string? sortBy = null,
    string? sortDir = null);

public enum MyAgendaFilter
{
    All = 0,
    Overdue = 1,
    Today = 2,
    Upcoming = 3,
    Done = 4
}

public sealed record MyAgendaRequest(
    MyAgendaFilter filter = MyAgendaFilter.All,
    int page = 1,
    int pageSize = 20,
    DateTime? from = null,
    DateTime? to = null,
    Guid? ownerId = null,
    string? timeZone = null);

public sealed record MyAgendaResponse(
    IReadOnlyList<MyAgendaItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    MyAgendaFilter Filter,
    DateTime GeneratedAtUtc);

public sealed record ActivityUpsertRequest(
    ActivityType type,
    string subject,
    string? body,
    DateTime? occurredAt,
    DateTime? dueAt,
    Guid? ownerUserId,
    Guid? companyId,
    Guid? contactId,
    Guid? opportunityId,
    Guid? leadId,

    byte[]? rowVersion = null,

    string? customLabel = null,

    ActivityPriority priority = ActivityPriority.Normal,
    DateTime? startAt = null,
    DateTime? endAt = null,
    bool isAllDay = false,
    string? timeZoneId = null,
    ActivityRecurrence recurrence = ActivityRecurrence.None,
    int recurrenceInterval = 1,
    DateTime? recurrenceUntil = null);

public sealed record ActivityCompleteRequest(
    ActivityOutcome outcome = ActivityOutcome.Successful,
    string? outcomeNotes = null);

public sealed record ActivityCancelRequest(string? reason = null);

public sealed record ActivityDto(
    Guid Id,
    ActivityType Type,
    string Subject,
    string? Body,
    DateTime? OccurredAt,
    DateTime? DueAt,
    DateTime? CompletedAt,
    ActivityStatus Status,
    Guid? OwnerUserId,
    string? OwnerName,
    Guid? CompanyId,
    string? CompanyName,
    Guid? ContactId,
    string? ContactName,
    Guid? OpportunityId,
    string? OpportunityTitle,
    Guid? LeadId,
    string? LeadName,
    DateTime CreatedAt,
    DateTime? UpdatedAt,

    byte[]? RowVersion = null,

    string? CustomLabel = null,
    ActivityPriority Priority = ActivityPriority.Normal,
    DateTime? StartAt = null,
    DateTime? EndAt = null,
    bool IsAllDay = false,
    string? TimeZoneId = null,
    ActivityOutcome? Outcome = null,
    string? OutcomeNotes = null,
    Guid? CompletedByUserId = null,
    string? CompletedByName = null,
    DateTime? CancelledAt = null,
    string? CancellationReason = null,
    ActivityRecurrence Recurrence = ActivityRecurrence.None,
    int RecurrenceInterval = 1,
    DateTime? RecurrenceUntil = null,
    Guid? SeriesId = null,
    int SeriesSequence = 0,

    DateTime? NextOccurrenceAt = null);

public sealed record MyAgendaItemDto(
    Guid Id,
    ActivityType Type,
    string Subject,
    string? Body,
    DateTime? OccurredAt,
    DateTime? DueAt,
    DateTime? CompletedAt,
    ActivityStatus Status,
    Guid? OwnerUserId,
    string? OwnerName,
    Guid? CompanyId,
    string? CompanyName,
    Guid? ContactId,
    string? ContactName,
    Guid? OpportunityId,
    string? OpportunityTitle,
    Guid? LeadId,
    string? LeadName,
    bool IsOverdue,
    bool IsDueToday,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? CustomLabel = null,
    ActivityPriority Priority = ActivityPriority.Normal,
    DateTime? StartAt = null,
    DateTime? EndAt = null,
    bool IsAllDay = false,
    string? TimeZoneId = null,
    ActivityOutcome? Outcome = null);
