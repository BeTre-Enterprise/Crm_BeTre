using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Notifications.Repositories;

public sealed class NotificationPipelineReader : INotificationPipelineReader
{
    private readonly LeadsDbContext _ctx;

    public NotificationPipelineReader(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    private sealed record Row(
        Guid Id,
        string Title,
        Guid OwnerUserId,
        string StageName,
        int? StageAttentionDays,
        DateTime CreatedAt,
        DateTime? EnteredCurrentStageAt,
        DateTime? NextActivityAt);

    public async Task<IReadOnlyList<OpportunityAttentionSignal>> GetOpportunityAttentionAsync(
        DateTime nowUtc,
        int limit,
        CancellationToken ct)
    {
        var take = limit <= 0 ? 100 : limit;

        var query =
            from opportunity in _ctx.Opportunities.AsNoTracking()
            where opportunity.Status == OpportunityStatus.Open && opportunity.OwnerUserId != null
            join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id
            orderby opportunity.EnteredCurrentStageAt ?? opportunity.CreatedAt
            select new Row(
                opportunity.Id,
                opportunity.Title,
                opportunity.OwnerUserId!.Value,
                stage.Name,
                stage.AttentionDays,
                opportunity.CreatedAt,
                opportunity.EnteredCurrentStageAt,
                _ctx.Activities
                    .Where(a => a.OpportunityId == opportunity.Id
                        && (a.Status == ActivityStatus.Open || a.Status == ActivityStatus.InProgress)
                        && a.DueAt != null)
                    .Min(a => a.DueAt));

        var rows = await query.Take(take).ToListAsync(ct);

        return rows
            .Select(row =>
            {
                var daysInStage = OpportunityAging.DaysInStage(row.EnteredCurrentStageAt, row.CreatedAt, nowUtc);
                var isStalled = OpportunityAging.IsStalled(OpportunityStatus.Open, daysInStage, row.StageAttentionDays);
                var hasNoNextStep = OpportunityAging.HasNoNextStep(OpportunityStatus.Open, row.NextActivityAt);

                if (!isStalled && !hasNoNextStep)
                    return null;

                return new OpportunityAttentionSignal(
                    row.Id,
                    row.Title,
                    row.OwnerUserId,
                    row.StageName,
                    daysInStage,
                    row.StageAttentionDays,
                    isStalled);
            })
            .Where(x => x is not null)
            .Select(x => x!)
            .ToList();
    }
}
