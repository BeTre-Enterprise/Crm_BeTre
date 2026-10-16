using BeTre.Leads.Application.Modules.Crm.Dtos;
using BeTre.Leads.Application.Modules.Crm.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Leads;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Crm.Repositories;

public sealed class CrmDashboardRepository : ICrmDashboardRepository
{
    private static readonly LeadStatus[] LeadStatuses =
    [
        LeadStatus.Created,
        LeadStatus.Emailed,
        LeadStatus.Processed,
        LeadStatus.Discarded
    ];

    private static readonly OpportunityStatus[] OpportunityStatuses =
    [
        OpportunityStatus.Open,
        OpportunityStatus.Won,
        OpportunityStatus.Lost
    ];

    private readonly LeadsDbContext _ctx;

    public CrmDashboardRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<CrmOverviewDto> GetOverviewAsync(CrmDashboardQueryRequest request, CancellationToken ct)
    {
        var generatedAt = DateTime.UtcNow;
        var today = generatedAt.Date;
        var tomorrow = today.AddDays(1);
        var upcomingLimit = today.AddDays(8);

        var leads = ApplyLeadFilters(_ctx.Leads.AsNoTracking(), request);
        var opportunities = ApplyOpportunityOwnerFilter(_ctx.Opportunities.AsNoTracking(), request.ownerId);
        var activities = ApplyActivityOwnerFilter(_ctx.Activities.AsNoTracking(), request.ownerId);
        var estimates = ApplyEstimateOwnerFilter(_ctx.Estimates.AsNoTracking(), request.ownerId);
        var proposals = ApplyProposalOwnerFilter(_ctx.Proposals.AsNoTracking(), request.ownerId);

        var leadStatusCounts = (await leads
            .GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToListAsync(ct))
            .ToDictionary(x => x.Status, x => x.Count);

        var opportunityStatusCounts = (await opportunities
            .GroupBy(x => x.Status)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToListAsync(ct))
            .ToDictionary(x => x.Status, x => x.Count);

        var opportunityStageCounts = await (
                from opportunity in opportunities.Where(x => x.Status == OpportunityStatus.Open)
                join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id
                group opportunity by new { opportunity.StageId, stage.Name } into stageGroup
                orderby stageGroup.Key.Name
                select new StageCountDto(
                    stageGroup.Key.StageId,
                    stageGroup.Key.Name,
                    stageGroup.Count(),
                    stageGroup.Sum(x => x.ExpectedValue ?? 0m)))
            .ToListAsync(ct);

        var overview = new CrmOverviewDto(
            generatedAt,
            request.from,
            request.to,
            request.ownerId,
            leads: new CrmLeadsOverviewDto(
                total: await leads.CountAsync(ct),
                newInPeriod: await PipeDateRange(leads, request, x => x.CreatedAt).CountAsync(ct),
                processedInPeriod: await PipeDateRange(
                        leads.Where(x => x.Status == LeadStatus.Processed),
                        request,
                        x => x.UpdatedAt ?? x.CreatedAt)
                    .CountAsync(ct),
                discardedInPeriod: await PipeDateRange(
                        leads.Where(x => x.Status == LeadStatus.Discarded),
                        request,
                        x => x.UpdatedAt ?? x.CreatedAt)
                    .CountAsync(ct),
                pendingOpen: await leads
                    .Where(x => x.Status == LeadStatus.Created || x.Status == LeadStatus.Emailed)
                    .CountAsync(ct),
                byStatus: ToStatusCounts(leadStatusCounts, LeadStatuses)),
            opportunities: new CrmOpportunitiesOverviewDto(
                totalOpen: await opportunities.CountAsync(x => x.Status == OpportunityStatus.Open, ct),
                openValueTotal: await opportunities
                    .Where(x => x.Status == OpportunityStatus.Open)
                    .SumAsync(x => x.ExpectedValue ?? 0m, ct),
                wonInPeriod: await PipeDateRange(
                        opportunities.Where(x => x.Status == OpportunityStatus.Won && x.WonAt != null),
                        request,
                        x => x.WonAt!.Value)
                    .CountAsync(ct),
                lostInPeriod: await PipeDateRange(
                        opportunities.Where(x => x.Status == OpportunityStatus.Lost && x.LostAt != null),
                        request,
                        x => x.LostAt!.Value)
                    .CountAsync(ct),
                byStatus: ToStatusCounts(opportunityStatusCounts, OpportunityStatuses),
                byStage: opportunityStageCounts),
            activities: new CrmActivitiesOverviewDto(
                open: await activities.CountAsync(x => x.Status == ActivityStatus.Open, ct),
                completedInPeriod: await PipeDateRange(
                        activities.Where(x => x.Status == ActivityStatus.Done && x.CompletedAt != null),
                        request,
                        x => x.CompletedAt!.Value)
                    .CountAsync(ct),
                overdue: await activities.CountAsync(x => x.Status == ActivityStatus.Open && x.DueAt != null && x.DueAt < today, ct),
                dueToday: await activities.CountAsync(x => x.Status == ActivityStatus.Open && x.DueAt >= today && x.DueAt < tomorrow, ct),
                upcoming: await activities.CountAsync(x => x.Status == ActivityStatus.Open && x.DueAt >= tomorrow && x.DueAt < upcomingLimit, ct)),
            estimates: new CrmEstimatesOverviewDto(
                drafts: await estimates.CountAsync(x => x.Status == EstimateStatus.Draft, ct),
                approvedInPeriod: await PipeDateRange(
                        estimates.Where(x => x.Status == EstimateStatus.Approved),
                        request,
                        x => x.UpdatedAt ?? x.CreatedAt)
                    .CountAsync(ct)),
            proposals: new CrmProposalsOverviewDto(
                drafts: await proposals.CountAsync(x => x.Status == ProposalStatus.Draft, ct),
                sent: await proposals.CountAsync(x => x.Status == ProposalStatus.Sent, ct),
                acceptedInPeriod: await PipeDateRange(
                        proposals.Where(x => x.Status == ProposalStatus.Accepted && x.AcceptedAt != null),
                        request,
                        x => x.AcceptedAt!.Value)
                    .CountAsync(ct),
                rejectedInPeriod: await PipeDateRange(
                        proposals.Where(x => x.Status == ProposalStatus.Rejected && x.RejectedAt != null),
                        request,
                        x => x.RejectedAt!.Value)
                    .CountAsync(ct),
                expired: await proposals.CountAsync(x =>
                    x.Status == ProposalStatus.Expired ||
                    (x.Status == ProposalStatus.Sent && x.ValidUntil != null && x.ValidUntil < generatedAt), ct)));

        return overview;
    }

    public async Task<CrmMyWorkDto> GetMyWorkAsync(Guid ownerId, CrmDashboardQueryRequest request, CancellationToken ct)
    {
        var generatedAt = DateTime.UtcNow;
        var today = generatedAt.Date;
        var tomorrow = today.AddDays(1);
        var upcomingLimit = today.AddDays(8);
        var ownerRequest = request with { ownerId = ownerId };

        var leads = PipeDateRange(
            ApplyLeadFilters(_ctx.Leads.AsNoTracking().Where(x => x.OwnerUserId == ownerId), ownerRequest),
            request,
            x => x.CreatedAt);
        var opportunities = PipeDateRange(
            _ctx.Opportunities.AsNoTracking().Where(x => x.OwnerUserId == ownerId),
            request,
            x => x.CreatedAt);
        var activities = PipeDateRange(
            _ctx.Activities.AsNoTracking().Where(x => x.OwnerUserId == ownerId),
            request,
            x => x.DueAt ?? x.CreatedAt);
        var estimates = PipeDateRange(
            ApplyEstimateOwnerFilter(_ctx.Estimates.AsNoTracking(), ownerId),
            request,
            x => x.CreatedAt);
        var proposals = PipeDateRange(
            ApplyProposalOwnerFilter(_ctx.Proposals.AsNoTracking(), ownerId),
            request,
            x => x.CreatedAt);

        var opportunityStageCounts = await (
                from opportunity in opportunities.Where(x => x.Status == OpportunityStatus.Open)
                join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id
                group opportunity by new { opportunity.StageId, stage.Name } into stageGroup
                orderby stageGroup.Key.Name
                select new StageCountDto(
                    stageGroup.Key.StageId,
                    stageGroup.Key.Name,
                    stageGroup.Count(),
                    stageGroup.Sum(x => x.ExpectedValue ?? 0m)))
            .ToListAsync(ct);

        var openActivities = activities.Where(x => x.Status == ActivityStatus.Open);
        var overdueActivitiesCount = await openActivities.CountAsync(x => x.DueAt != null && x.DueAt < today, ct);
        var pendingLeadsCount = await leads.CountAsync(x => x.Status == LeadStatus.Created || x.Status == LeadStatus.Emailed, ct);
        var expiredSentProposalsCount = await proposals.CountAsync(x => x.Status == ProposalStatus.Sent && x.ValidUntil != null && x.ValidUntil < generatedAt, ct);

        return new CrmMyWorkDto(
            generatedAt,
            request.from,
            request.to,
            ownerId,
            assignedLeads: new AssignedLeadsSummaryDto(
                total: await leads.CountAsync(ct),
                pendingActive: pendingLeadsCount),
            assignedOpportunities: new AssignedOpportunitiesSummaryDto(
                open: await opportunities.CountAsync(x => x.Status == OpportunityStatus.Open, ct),
                openValue: await opportunities
                    .Where(x => x.Status == OpportunityStatus.Open)
                    .SumAsync(x => x.ExpectedValue ?? 0m, ct),
                byStage: opportunityStageCounts),
            myActivities: new MyActivitiesSummaryDto(
                open: await openActivities.CountAsync(ct),
                overdue: overdueActivitiesCount,
                today: await openActivities.CountAsync(x => x.DueAt >= today && x.DueAt < tomorrow, ct),
                upcoming: await openActivities.CountAsync(x => x.DueAt >= tomorrow && x.DueAt < upcomingLimit, ct)),
            myProposals: new MyProposalsSummaryDto(
                drafts: await proposals.CountAsync(x => x.Status == ProposalStatus.Draft, ct),
                sentAwaitingReturn: await proposals.CountAsync(x => x.Status == ProposalStatus.Sent, ct)),
            myEstimates: new MyEstimatesSummaryDto(
                drafts: await estimates.CountAsync(x => x.Status == EstimateStatus.Draft, ct)),
            attention: BuildAttention(pendingLeadsCount, overdueActivitiesCount, expiredSentProposalsCount));
    }

    private static IQueryable<Lead> ApplyLeadFilters(IQueryable<Lead> query, CrmDashboardQueryRequest request)
    {
        if (request.ownerId is not null)
            query = query.Where(x => x.OwnerUserId == request.ownerId);

        return query;
    }

    private static IQueryable<Opportunity> ApplyOpportunityOwnerFilter(IQueryable<Opportunity> query, Guid? ownerId)
    {
        return ownerId is null ? query : query.Where(x => x.OwnerUserId == ownerId);
    }

    private static IQueryable<Activity> ApplyActivityOwnerFilter(IQueryable<Activity> query, Guid? ownerId)
    {
        return ownerId is null ? query : query.Where(x => x.OwnerUserId == ownerId);
    }

    private IQueryable<Estimate> ApplyEstimateOwnerFilter(IQueryable<Estimate> query, Guid? ownerId)
    {
        return ownerId is null
            ? query
            : query.Where(x => _ctx.Opportunities.Any(o => o.Id == x.OpportunityId && o.OwnerUserId == ownerId));
    }

    private IQueryable<Proposal> ApplyProposalOwnerFilter(IQueryable<Proposal> query, Guid? ownerId)
    {
        return ownerId is null
            ? query
            : query.Where(x => _ctx.Opportunities.Any(o => o.Id == x.OpportunityId && o.OwnerUserId == ownerId));
    }

    private static IQueryable<T> PipeDateRange<T>(
        IQueryable<T> query,
        CrmDashboardQueryRequest request,
        System.Linq.Expressions.Expression<Func<T, DateTime>> selector)
    {
        if (request.from is null && request.to is null)
            return query;

        var parameter = selector.Parameters[0];
        System.Linq.Expressions.Expression body = System.Linq.Expressions.Expression.Constant(true);

        if (request.from is not null)
            body = System.Linq.Expressions.Expression.AndAlso(
                System.Linq.Expressions.Expression.GreaterThanOrEqual(selector.Body, System.Linq.Expressions.Expression.Constant(request.from.Value)),
                body);

        if (request.to is not null)
            body = System.Linq.Expressions.Expression.AndAlso(
                System.Linq.Expressions.Expression.LessThanOrEqual(selector.Body, System.Linq.Expressions.Expression.Constant(request.to.Value)),
                body);

        return query.Where(System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(body, parameter));
    }

    private static IReadOnlyCollection<StatusCountDto> ToStatusCounts<TEnum>(
        IReadOnlyDictionary<TEnum, int> counts,
        IReadOnlyCollection<TEnum> statuses)
        where TEnum : struct, Enum
    {
        return statuses
            .Select(status => new StatusCountDto(
                status.ToString(),
                counts.TryGetValue(status, out var count) ? count : 0))
            .ToArray();
    }

    private static IReadOnlyCollection<AttentionItemDto> BuildAttention(
        int pendingLeads,
        int overdueActivities,
        int expiredSentProposals)
    {
        var items = new List<AttentionItemDto>();

        if (pendingLeads > 0)
            items.Add(new AttentionItemDto("Leads", "Leads pendentes de tratamento", pendingLeads, "warning"));

        if (overdueActivities > 0)
            items.Add(new AttentionItemDto("Activities", "Atividades atrasadas", overdueActivities, "danger"));

        if (expiredSentProposals > 0)
            items.Add(new AttentionItemDto("Proposals", "Propostas enviadas com validade vencida", expiredSentProposals, "warning"));

        return items;
    }
}
