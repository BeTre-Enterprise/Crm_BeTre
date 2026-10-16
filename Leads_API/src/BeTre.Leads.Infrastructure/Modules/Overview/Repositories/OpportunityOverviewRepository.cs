using BeTre.Leads.Application.Modules.Overview;
using BeTre.Leads.Application.Modules.Opportunities.Terms;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Overview.Repositories;

public sealed class OpportunityOverviewRepository : IOpportunityOverviewRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityOverviewRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<OpportunityOverviewDto?> GetAsync(Guid opportunityId, int listSize, CancellationToken ct)
    {
        var opportunity = await (
            from o in _ctx.Opportunities.AsNoTracking().Where(x => x.Id == opportunityId)
            join stage in _ctx.OpportunityStages.AsNoTracking() on o.StageId equals stage.Id into stages
            from stage in stages.DefaultIfEmpty()
            join category in _ctx.OpportunityCategories.AsNoTracking() on o.CategoryId equals category.Id into categories
            from category in categories.DefaultIfEmpty()
            join source in _ctx.CommercialSources.AsNoTracking() on o.SourceId equals source.Id into sources
            from source in sources.DefaultIfEmpty()
            join reason in _ctx.OpportunityLossReasons.AsNoTracking() on o.LossReasonId equals reason.Id into reasons
            from reason in reasons.DefaultIfEmpty()
            select new
            {
                o.Id,
                o.Title,
                o.Status,
                o.StageId,
                StageName = stage == null ? null : stage.Name,
                o.CategoryId,
                CategoryName = category == null ? null : category.Name,
                o.SourceId,
                SourceName = source == null ? null : source.Name,
                o.ExpectedValue,
                o.RevenueRecurrence,
                o.Probability,
                o.ExpectedCloseDate,
                o.WonAt,
                o.LostAt,
                o.LostReason,
                o.LossReasonId,
                LossReasonName = reason == null ? null : reason.Name,
                o.CreatedAt,
                o.UpdatedAt,
                o.CompanyId,
                o.PrimaryContactId,
                o.OwnerUserId,
                o.ConvertedFromLeadId,
                o.EnteredCurrentStageAt,
                StageAttentionDays = stage == null ? null : stage.AttentionDays
            }).SingleOrDefaultAsync(ct);

        if (opportunity is null)
            return null;

        var company = await _ctx.Companies.AsNoTracking()
            .Where(x => x.Id == opportunity.CompanyId)
            .Select(x => new OpportunityCompanyDto(x.Id, x.Name, x.TradeName, x.IsArchived))
            .SingleOrDefaultAsync(ct);

        if (company is null)
            return null;

        var primaryContact = opportunity.PrimaryContactId is not { } primaryContactId
            ? null
            : await _ctx.Contacts.AsNoTracking()
                .Where(x => x.Id == primaryContactId)
                .Select(x => new OverviewContactDto(
                    x.Id, x.Name, x.Title, x.Email, x.Phone, x.IsPrimary, x.OwnerUserId))
                .SingleOrDefaultAsync(ct);

        var owner = opportunity.OwnerUserId is not { } ownerId
            ? null
            : await _ctx.Users.AsNoTracking()
                .Where(x => x.Id == ownerId)
                .Select(x => new OverviewPersonDto(x.Id, x.Name, x.Email))
                .SingleOrDefaultAsync(ct);

        var activities = _ctx.Activities.AsNoTracking().Where(x => x.OpportunityId == opportunityId);
        var now = DateTime.UtcNow;

        var stakeholderContactIds = _ctx.OpportunityStakeholders.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .Select(x => x.ContactId);

        var activityContactIds = activities
            .Where(x => x.ContactId != null)
            .Select(x => x.ContactId!.Value);

        var involvedContacts = await _ctx.Contacts.AsNoTracking().IgnoreQueryFilters()
            .Where(x => stakeholderContactIds.Contains(x.Id)
                || activityContactIds.Contains(x.Id)
                || x.Id == opportunity.PrimaryContactId)
            .OrderByDescending(x => x.Id == opportunity.PrimaryContactId)
            .ThenBy(x => x.Name)
            .Take(listSize)
            .Select(x => new OverviewContactDto(
                x.Id, x.Name, x.Title, x.Email, x.Phone, x.IsPrimary, x.OwnerUserId))
            .ToArrayAsync(ct);

        var stageHistory = await BuildStageHistoryAsync(opportunityId, ct);

        var lastInteractionAt = await _ctx.TimelineEvents.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId ||
                (x.SubjectType == TimelineEntityTypes.Opportunity && x.SubjectId == opportunityId))
            .MaxAsync(x => (DateTime?)x.OccurredAt, ct);

        var agenda = await activities
            .GroupBy(_ => 1)
            .Select(g => new
            {
                OpenCount = g.Count(x => x.Status == ActivityStatus.Open),
                OverdueCount = g.Count(x =>
                    x.Status == ActivityStatus.Open && x.DueAt != null && x.DueAt < now),
                NextAt = g.Min(x =>
                    x.Status == ActivityStatus.Open && x.DueAt != null ? x.DueAt : null),
            })
            .SingleOrDefaultAsync(ct);

        var nextActivityAt = agenda?.NextAt;

        var daysInStage = OpportunityAging.DaysInStage(opportunity.EnteredCurrentStageAt, opportunity.CreatedAt, now);

        var metrics = new OpportunityMetricsDto(
            OpenActivityCount: agenda?.OpenCount ?? 0,
            OverdueActivityCount: agenda?.OverdueCount ?? 0,
            EstimateCount: await _ctx.Estimates.AsNoTracking().CountAsync(x => x.OpportunityId == opportunityId, ct),
            ProposalCount: await _ctx.Proposals.AsNoTracking().CountAsync(x => x.OpportunityId == opportunityId, ct),
            NoteCount: await _ctx.Notes.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Opportunity && x.EntityId == opportunityId, ct),
            AttachmentCount: await _ctx.AttachmentMetadata.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Opportunity && x.EntityId == opportunityId, ct),
            LastInteractionAt: lastInteractionAt,
            NextActivityAt: nextActivityAt,
            DaysInCurrentStage: daysInStage,
            AgeInDays: DaysBetween(opportunity.CreatedAt, now),
            StakeholderCount: await _ctx.OpportunityStakeholders.AsNoTracking()
                .CountAsync(x => x.OpportunityId == opportunityId, ct),
            DaysSinceLastActivity: OpportunityAging.DaysSinceLastActivity(lastInteractionAt, now),
            StageAttentionDays: opportunity.StageAttentionDays,
            IsStalled: OpportunityAging.IsStalled(opportunity.Status, daysInStage, opportunity.StageAttentionDays),
            HasNoNextStep: OpportunityAging.HasNoNextStep(opportunity.Status, nextActivityAt),
            IsCloseDateOverdue: OpportunityAging.IsCloseDateOverdue(opportunity.Status, opportunity.ExpectedCloseDate, now));

        var upcomingActivities = await activities
            .Where(x => x.Status == ActivityStatus.Open)
            .OrderBy(x => x.DueAt == null)
            .ThenBy(x => x.DueAt)
            .Take(listSize)
            .Select(x => new OverviewActivityDto(
                x.Id, x.Type.ToString(), x.Subject, x.Status.ToString(), x.DueAt, x.OwnerUserId))
            .ToArrayAsync(ct);

        var estimates = await _ctx.Estimates.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderByDescending(x => x.Version)
            .Take(listSize)
            .Select(x => new OverviewEstimateDto(
                x.Id, x.OpportunityId, x.Version, x.Status.ToString(), x.FinalPrice, x.Currency, x.CreatedAt))
            .ToArrayAsync(ct);

        var proposals = await _ctx.Proposals.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderByDescending(x => x.Version)
            .Take(listSize)
            .Select(x => new OverviewProposalDto(
                x.Id, x.OpportunityId, x.Version, x.Status.ToString(), x.FinalPrice, x.Currency,
                x.SentAt, x.AcceptedAt, x.CreatedAt))
            .ToArrayAsync(ct);

        var leads = await _ctx.Leads.AsNoTracking()
            .Where(x => x.ConvertedOpportunityId == opportunityId)
            .OrderByDescending(x => x.QualifiedAt ?? x.CreatedAt)
            .Take(listSize)
            .Select(x => new OverviewLeadDto(
                x.Id, x.Name, x.Email.Value, x.Status.ToString(), x.CreatedAt, x.QualifiedAt))
            .ToArrayAsync(ct);

        var terms = await _ctx.OpportunityTerms.AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAt)
            .ToArrayAsync(ct);

        return new OpportunityOverviewDto(
            opportunity.Id,
            opportunity.Title,
            opportunity.Status.ToString(),
            opportunity.StageId,
            opportunity.StageName,
            opportunity.CategoryId,
            opportunity.CategoryName,
            opportunity.SourceId,
            opportunity.SourceName,
            opportunity.ExpectedValue,
            opportunity.RevenueRecurrence.ToString(),
            opportunity.Probability,

            opportunity.ExpectedValue is { } value && opportunity.Probability is { } probability
                ? decimal.Round(value * probability, 2)
                : null,

            opportunity.ExpectedCloseDate,
            opportunity.WonAt,
            opportunity.LostAt,
            opportunity.LostReason,
            opportunity.LossReasonId,
            opportunity.LossReasonName,
            opportunity.CreatedAt,
            opportunity.UpdatedAt,
            company,
            primaryContact,
            owner,
            metrics,
            involvedContacts,
            upcomingActivities,
            estimates,
            proposals,
            stageHistory,
            leads,
            terms.Select(x => new OpportunityTermDto(
                x.Id,
                x.OpportunityId,
                x.Label,
                x.Nature,
                x.Amount,
                x.Currency,
                x.Frequency,
                x.IntervalMonths,
                x.PeriodInMonths(),
                x.StartDate,
                x.EndDate,
                x.CycleCount,
                x.IsIndefinite,
                x.Counterpart,
                x.Description,
                x.SortOrder,
                x.CreatedAt,
                x.UpdatedAt)).ToArray(),
            OpportunityCommercialSummaryDto.From(
                OpportunityCommercialMetrics.Summarize(terms, opportunity.Probability)));
    }

    private async Task<IReadOnlyList<OpportunityStageStepDto>> BuildStageHistoryAsync(
        Guid opportunityId,
        CancellationToken ct)
    {
        var steps = await (
            from history in _ctx.OpportunityStageHistory.AsNoTracking()
                .Where(x => x.OpportunityId == opportunityId)
            join fromStage in _ctx.OpportunityStages.AsNoTracking() on history.FromStageId equals fromStage.Id into fromStages
            from fromStage in fromStages.DefaultIfEmpty()
            join toStage in _ctx.OpportunityStages.AsNoTracking() on history.ToStageId equals toStage.Id into toStages
            from toStage in toStages.DefaultIfEmpty()
            orderby history.ChangedAt descending
            select new
            {
                history.Id,
                history.FromStageId,
                FromStageName = fromStage == null ? null : fromStage.Name,
                history.ToStageId,
                ToStageName = toStage == null ? null : toStage.Name,
                history.Reason,
                history.ChangedByUserId,
                history.ChangedAt
            })
            .Take(OpportunityOverviewService.StageHistorySize)
            .ToArrayAsync(ct);

        var now = DateTime.UtcNow;

        return [.. steps.Select((step, index) => new OpportunityStageStepDto(
            step.Id,
            step.FromStageId,
            step.FromStageName,
            step.ToStageId,
            step.ToStageName,
            step.Reason,
            step.ChangedByUserId,
            step.ChangedAt,
            DaysBetween(step.ChangedAt, index == 0 ? now : steps[index - 1].ChangedAt)))];
    }

    private static int DaysBetween(DateTime start, DateTime end)
    {
        var days = (int)(end.Date - start.Date).TotalDays;
        return days < 0 ? 0 : days;
    }
}
