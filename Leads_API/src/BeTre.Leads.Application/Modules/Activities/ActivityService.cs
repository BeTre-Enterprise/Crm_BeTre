using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Activities.Dtos;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;
using BeTre.Leads.Application.Common.Time;

namespace BeTre.Leads.Application.Modules.Activities;

public sealed class ActivityService : IActivityService
{
    private readonly IActivityRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly IValidator<ActivityUpsertRequest> _validator;
    private readonly INotificationDispatcher _notifications;

    public ActivityService(
        IActivityRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        IValidator<ActivityUpsertRequest> validator,
        INotificationDispatcher notifications)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _validator = validator;
        _notifications = notifications;
    }

    public Task<PagedResult<ActivityDto>> SearchAsync(ActivityListRequest request, CancellationToken ct)
    {
        var window = ResolveDayWindow(request.timeZone);
        return _repo.SearchAsync(request, window, ct);
    }

    public Task<MyAgendaResponse> SearchMyAgendaAsync(
        Guid userId,
        bool canViewAllOwners,
        MyAgendaRequest request,
        CancellationToken ct)
    {
        if (userId == Guid.Empty)
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        var window = ResolveDayWindow(request.timeZone);
        var ownerUserId = canViewAllOwners ? request.ownerId : userId;

        return _repo.SearchMyAgendaAsync(
            ownerUserId,
            request,
            window.NowUtc,
            window.TodayStartUtc,
            window.TomorrowStartUtc,
            ct);
    }

    public Task<ActivityDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<ActivityDto> CreateAsync(ActivityUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var activity = Activity.Create(ToDraft(request));

        await _repo.AddAsync(activity, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(activity.Id, ct) ?? Map(activity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityCreate,
            EntityType: "Activity",
            EntityId: activity.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordActivityEventAsync(activity, TimelineEventTypes.ActivityCreated,
            $"Atividade registrada: {activity.Subject}", activity.CreatedAt, "created", ct);

        return dto;
    }

    public async Task<ActivityDto?> UpdateAsync(Guid id, ActivityUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, ct);

        var activity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (activity is null)
            return null;

        ConcurrencyGuard.EnsureMatches(request.rowVersion, activity.RowVersion);

        var oldValues = JsonSerializer.Serialize(Map(activity));
        activity.Update(ToDraft(request));

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(activity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityUpdate,
            EntityType: "Activity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<ActivityDto?> StartAsync(Guid id, CancellationToken ct)
    {
        var activity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (activity is null)
            return null;

        var oldValues = JsonSerializer.Serialize(new { activity.Status });
        activity.Start();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityStart,
            EntityType: "Activity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(new { activity.Status })), ct);

        return await _repo.GetDtoByIdAsync(id, ct) ?? Map(activity);
    }

    public async Task<ActivityDto?> CompleteAsync(
        Guid id,
        ActivityCompleteRequest request,
        Guid? actorUserId,
        CancellationToken ct)
    {
        var activity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (activity is null)
            return null;

        var oldValues = JsonSerializer.Serialize(new { activity.Status, activity.CompletedAt, activity.Outcome });
        activity.Complete(DateTime.UtcNow, actorUserId, request.outcome, request.outcomeNotes);

        var spawned = await BuildNextOccurrenceAsync(activity, ct);
        if (spawned is not null)
            await _repo.AddAsync(spawned, ct);

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(activity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityComplete,
            EntityType: "Activity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(new
            {
                activity.Status,
                activity.CompletedAt,
                activity.CompletedByUserId,
                activity.Outcome,
                NextOccurrenceId = spawned?.Id
            })), ct);

        await _notifications.ResolveAsync(
            "Activity",
            id,
            [NotificationCatalog.ActivityOverdue, NotificationCatalog.ActivityDueToday],
            ct);

        await RecordActivityEventAsync(activity, TimelineEventTypes.ActivityCompleted,
            $"Atividade concluida: {activity.Subject}", activity.CompletedAt, "completed", ct);

        if (spawned is not null)
        {
            await RecordActivityEventAsync(spawned, TimelineEventTypes.ActivityCreated,
                $"Atividade recorrente agendada: {spawned.Subject}", spawned.CreatedAt, "created", ct);
        }

        return dto;
    }

    public async Task<ActivityDto?> CancelAsync(Guid id, ActivityCancelRequest request, CancellationToken ct)
    {
        var activity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (activity is null)
            return null;

        var oldValues = JsonSerializer.Serialize(new { activity.Status });
        activity.Cancel(DateTime.UtcNow, request.reason);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(activity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityCancel,
            EntityType: "Activity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(new
            {
                activity.Status,
                activity.CancelledAt,
                activity.CancellationReason
            })), ct);

        await _notifications.ResolveAsync(
            "Activity",
            id,
            [NotificationCatalog.ActivityOverdue, NotificationCatalog.ActivityDueToday],
            ct);

        await RecordActivityEventAsync(activity, TimelineEventTypes.ActivityCancelled,
            $"Atividade cancelada: {activity.Subject}", activity.CancelledAt, "cancelled", ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var activity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (activity is null)
            return false;

        var oldValues = JsonSerializer.Serialize(Map(activity));
        activity.SoftDelete();
        await _uow.CommitAsync(ct);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ActivityDelete,
            EntityType: "Activity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);

        await RecordActivityEventAsync(activity, TimelineEventTypes.ActivityCancelled,
            $"Atividade removida: {activity.Subject}", DateTime.UtcNow, "deleted", ct);

        return true;
    }

    private async Task<Activity?> BuildNextOccurrenceAsync(Activity activity, CancellationToken ct)
    {
        var next = activity.BuildNextOccurrence();
        if (next is null || next.SeriesId is not { } seriesId)
            return null;

        return await _repo.SeriesOccurrenceExistsAsync(seriesId, next.SeriesSequence, ct)
            ? null
            : next;
    }

    private Task RecordActivityEventAsync(
        Activity activity,
        string type,
        string title,
        DateTime? occurredAt,
        string stage,
        CancellationToken ct)
    {
        var subjectType = activity.OpportunityId is not null ? TimelineEntityTypes.Opportunity
            : activity.ContactId is not null ? TimelineEntityTypes.Contact
            : activity.CompanyId is not null ? TimelineEntityTypes.Company
            : TimelineEntityTypes.Lead;

        var subjectId = activity.OpportunityId ?? activity.ContactId ?? activity.CompanyId ?? activity.LeadId;

        if (subjectId is not { } id)
            return Task.CompletedTask;

        return _timeline.RecordAsync(new TimelineAppendRequest(
            subjectType,
            id,
            type,
            title,
            Summary: BuildSummary(activity),
            OccurredAt: occurredAt ?? DateTime.UtcNow,
            ActorUserId: activity.CompletedByUserId ?? activity.OwnerUserId,
            LeadId: activity.LeadId,
            CompanyId: activity.CompanyId,
            ContactId: activity.ContactId,
            OpportunityId: activity.OpportunityId,
            Metadata: new Dictionary<string, string?>
            {
                ["activityId"] = activity.Id.ToString(),
                ["activityType"] = activity.Type.ToString(),
                ["activityLabel"] = activity.CustomLabel,
                ["status"] = activity.Status.ToString(),
                ["priority"] = activity.Priority.ToString(),
                ["dueAt"] = activity.DueAt?.ToString("O"),
                ["startAt"] = activity.StartAt?.ToString("O"),
                ["completedAt"] = activity.CompletedAt?.ToString("O"),
                ["completedByUserId"] = activity.CompletedByUserId?.ToString(),

                ["outcome"] = activity.Outcome?.ToString(),
                ["outcomeNotes"] = activity.OutcomeNotes,
                ["cancellationReason"] = activity.CancellationReason,
                ["seriesId"] = activity.SeriesId?.ToString(),
                ["seriesSequence"] = activity.SeriesId is null ? null : activity.SeriesSequence.ToString()
            },
            SourceEventId: $"activity-{stage}:{activity.Id}"), ct);
    }

    private static string BuildSummary(Activity activity)
    {
        var label = activity.CustomLabel ?? activity.Type.ToString();
        return activity.Outcome is { } outcome
            ? $"{label} - {activity.Status} ({outcome})"
            : $"{label} - {activity.Status}";
    }

    private static ActivityDraft ToDraft(ActivityUpsertRequest request)
    {
        return new ActivityDraft(
            request.type,
            request.subject,
            request.body,
            request.customLabel,
            request.priority,
            request.occurredAt,
            request.startAt,
            request.dueAt,
            request.endAt,
            request.isAllDay,
            request.timeZoneId,
            request.recurrence,
            request.recurrenceInterval,
            request.recurrenceUntil,
            request.ownerUserId,
            request.companyId,
            request.contactId,
            request.opportunityId,
            request.leadId);
    }

    private async Task ValidateAsync(ActivityUpsertRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        if (request.ownerUserId is Guid ownerUserId && !await _repo.UserExistsAsync(ownerUserId, ct))
            throw new ValidationException("OwnerUserId não encontrado.");

        if (request.companyId is Guid companyId && !await _repo.CompanyExistsAsync(companyId, ct))
            throw new ValidationException("CompanyId não encontrado.");

        if (request.contactId is Guid contactId && !await _repo.ContactExistsAsync(contactId, ct))
            throw new ValidationException("ContactId não encontrado.");

        if (request.opportunityId is Guid opportunityId && !await _repo.OpportunityExistsAsync(opportunityId, ct))
            throw new ValidationException("OpportunityId não encontrado.");

        if (request.leadId is Guid leadId && !await _repo.LeadExistsAsync(leadId, ct))
            throw new ValidationException("LeadId não encontrado.");
    }

    private static ActivityDto Map(Activity activity)
    {
        return new ActivityDto(
            activity.Id,
            activity.Type,
            activity.Subject,
            activity.Body,
            activity.OccurredAt,
            activity.DueAt,
            activity.CompletedAt,
            activity.Status,
            activity.OwnerUserId,
            OwnerName: null,
            activity.CompanyId,
            CompanyName: null,
            activity.ContactId,
            ContactName: null,
            activity.OpportunityId,
            OpportunityTitle: null,
            activity.LeadId,
            LeadName: null,
            activity.CreatedAt,
            activity.UpdatedAt,
            activity.RowVersion,
            activity.CustomLabel,
            activity.Priority,
            activity.StartAt,
            activity.EndAt,
            activity.IsAllDay,
            activity.TimeZoneId,
            activity.Outcome,
            activity.OutcomeNotes,
            activity.CompletedByUserId,
            CompletedByName: null,
            activity.CancelledAt,
            activity.CancellationReason,
            activity.Recurrence,
            activity.RecurrenceInterval,
            activity.RecurrenceUntil,
            activity.SeriesId,
            activity.SeriesSequence,
            activity.PeekNextOccurrenceAt());
    }

    private static ActivityDayWindow ResolveDayWindow(string? timeZoneId)
    {
        var nowUtc = DateTime.UtcNow;
        var timeZone = CrmTimeZone.Resolve(timeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone);
        var localToday = DateTime.SpecifyKind(localNow.Date, DateTimeKind.Unspecified);

        return new ActivityDayWindow(
            nowUtc,
            TimeZoneInfo.ConvertTimeToUtc(localToday, timeZone),
            TimeZoneInfo.ConvertTimeToUtc(localToday.AddDays(1), timeZone));
    }

}
