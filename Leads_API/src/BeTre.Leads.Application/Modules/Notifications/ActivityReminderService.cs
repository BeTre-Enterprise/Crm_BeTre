using System.Text.Json;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Activities.Interfaces;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Activities;

namespace BeTre.Leads.Application.Modules.Notifications;

public sealed class ActivityReminderService : IActivityReminderService
{

    public const string OverdueActivityType = NotificationCatalog.ActivityOverdue;

    private readonly IActivityRepository _activities;
    private readonly INotificationDispatcher _dispatcher;
    private readonly INotificationPipelineReader _pipeline;
    private readonly IUnitOfWork _uow;

    public ActivityReminderService(
        IActivityRepository activities,
        INotificationDispatcher dispatcher,
        INotificationPipelineReader pipeline,
        IUnitOfWork uow)
    {
        _activities = activities;
        _dispatcher = dispatcher;
        _pipeline = pipeline;
        _uow = uow;
    }

    public async Task<int> GenerateOverdueActivityRemindersAsync(DateTime nowUtc, CancellationToken ct)
    {
        var created = 0;

        created += await GenerateOverdueRemindersAsync(nowUtc, ct);
        created += await GenerateDueTodayRemindersAsync(nowUtc, ct);
        created += await GeneratePipelineRemindersAsync(nowUtc, ct);

        if (created > 0)
            await _uow.CommitAsync(ct);

        return created;
    }

    private async Task<int> GenerateOverdueRemindersAsync(DateTime nowUtc, CancellationToken ct)
    {
        var activities = await _activities.GetOpenOverdueForReminderAsync(nowUtc, limit: 100, ct);
        var created = 0;

        foreach (var activity in activities)
        {
            if (activity.OwnerUserId is not Guid ownerUserId)
                continue;

            var dispatched = await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
                ownerUserId,
                NotificationCatalog.ActivityOverdue,
                "Atividade atrasada",
                $"A atividade \"{activity.Subject}\" está atrasada.",
                activity.Id,
                MetadataJson: JsonSerializer.Serialize(new
                {
                    activityId = activity.Id,
                    activityType = activity.Type.ToString(),
                    priority = activity.Priority.ToString(),
                    dueAt = activity.DueAt,
                    generatedAtUtc = nowUtc
                }),
                OccurredAtUtc: nowUtc), ct);

            if (dispatched is not null)
                created++;
        }

        return created;
    }

    private async Task<int> GenerateDueTodayRemindersAsync(DateTime nowUtc, CancellationToken ct)
    {
        var timeZone = ResolveOperationTimeZone();
        var localToday = DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone).Date, DateTimeKind.Unspecified);

        var todayStartUtc = TimeZoneInfo.ConvertTimeToUtc(localToday, timeZone);
        var tomorrowStartUtc = TimeZoneInfo.ConvertTimeToUtc(localToday.AddDays(1), timeZone);

        var activities = await _activities.GetOpenDueInWindowForReminderAsync(
            todayStartUtc, tomorrowStartUtc, limit: 100, ct);

        var created = 0;

        foreach (var activity in activities)
        {
            if (activity.OwnerUserId is not Guid ownerUserId)
                continue;

            var dispatched = await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
                ownerUserId,
                NotificationCatalog.ActivityDueToday,
                "Atividade para hoje",
                $"A atividade \"{activity.Subject}\" vence hoje.",
                activity.Id,
                MetadataJson: JsonSerializer.Serialize(new
                {
                    activityId = activity.Id,
                    activityType = activity.Type.ToString(),
                    priority = activity.Priority.ToString(),
                    dueAt = activity.DueAt,
                    generatedAtUtc = nowUtc
                }),
                OccurredAtUtc: nowUtc), ct);

            if (dispatched is not null)
                created++;
        }

        return created;
    }

    private static TimeZoneInfo ResolveOperationTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    private async Task<int> GeneratePipelineRemindersAsync(DateTime nowUtc, CancellationToken ct)
    {
        var signals = await _pipeline.GetOpportunityAttentionAsync(nowUtc, limit: 100, ct);
        var created = 0;

        foreach (var signal in signals)
        {
            var type = signal.IsStalled
                ? NotificationCatalog.OpportunityStalled
                : NotificationCatalog.OpportunityNoNextAction;

            var message = signal.IsStalled
                ? $"\"{signal.Title}\" está há {signal.DaysInStage} dias em {signal.StageName}."
                : $"\"{signal.Title}\" está aberto sem próxima conversa agendada.";

            var dispatched = await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
                signal.OwnerUserId,
                type,
                signal.IsStalled ? "Negócio parado" : "Negócio sem próximo passo",
                message,
                signal.OpportunityId,
                MetadataJson: JsonSerializer.Serialize(new
                {
                    opportunityId = signal.OpportunityId,
                    stageName = signal.StageName,
                    daysInStage = signal.DaysInStage,
                    stageAttentionDays = signal.StageAttentionDays,
                    generatedAtUtc = nowUtc
                }),
                OccurredAtUtc: nowUtc), ct);

            if (dispatched is not null)
                created++;
        }

        return created;
    }
}
