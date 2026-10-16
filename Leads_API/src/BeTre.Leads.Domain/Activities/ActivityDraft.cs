namespace BeTre.Leads.Domain.Activities;

public sealed record ActivityDraft(
    ActivityType Type,
    string Subject,
    string? Body = null,
    string? CustomLabel = null,
    ActivityPriority Priority = ActivityPriority.Normal,
    DateTime? OccurredAt = null,
    DateTime? StartAt = null,
    DateTime? DueAt = null,
    DateTime? EndAt = null,
    bool IsAllDay = false,
    string? TimeZoneId = null,
    ActivityRecurrence Recurrence = ActivityRecurrence.None,
    int RecurrenceInterval = 1,
    DateTime? RecurrenceUntil = null,
    Guid? OwnerUserId = null,
    Guid? CompanyId = null,
    Guid? ContactId = null,
    Guid? OpportunityId = null,
    Guid? LeadId = null);
