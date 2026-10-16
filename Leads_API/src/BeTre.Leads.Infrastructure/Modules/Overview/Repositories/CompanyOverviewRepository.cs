using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Overview.Repositories;

public sealed class CompanyOverviewRepository : ICompanyOverviewRepository
{
    private readonly LeadsDbContext _ctx;

    public CompanyOverviewRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<CompanyOverviewDto?> GetAsync(Guid companyId, int listSize, CancellationToken ct)
    {
        var company = await _ctx.Companies.AsNoTracking()
            .Where(x => x.Id == companyId)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.TradeName,
                x.Cnpj,
                x.Website,
                x.Industry,
                x.SizeRange,
                x.Notes,
                x.IsArchived,
                x.CreatedAt,
                x.UpdatedAt,
                x.OwnerUserId
            })
            .SingleOrDefaultAsync(ct);

        if (company is null)
            return null;

        var owner = company.OwnerUserId is not { } ownerId
            ? null
            : await _ctx.Users.AsNoTracking()
                .Where(x => x.Id == ownerId)
                .Select(x => new OverviewPersonDto(x.Id, x.Name, x.Email))
                .SingleOrDefaultAsync(ct);

        var contacts = _ctx.Contacts.AsNoTracking().Where(x => x.CompanyId == companyId);
        var opportunities = _ctx.Opportunities.AsNoTracking().Where(x => x.CompanyId == companyId);
        var activities = _ctx.Activities.AsNoTracking().Where(x => x.CompanyId == companyId);

        var now = DateTime.UtcNow;

        var deals = await opportunities
            .GroupBy(_ => 1)
            .Select(g => new
            {
                OpenCount = g.Count(x => x.Status == OpportunityStatus.Open),

                OpenValue = g.Sum(x => x.Status == OpportunityStatus.Open ? x.ExpectedValue ?? 0m : 0m),
                WonCount = g.Count(x => x.Status == OpportunityStatus.Won),
                WonValue = g.Sum(x => x.Status == OpportunityStatus.Won ? x.ExpectedValue ?? 0m : 0m),
                LostCount = g.Count(x => x.Status == OpportunityStatus.Lost),
            })
            .SingleOrDefaultAsync(ct);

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

        var metrics = new CompanyMetricsDto(
            ContactCount: await contacts.CountAsync(ct),
            OpenOpportunityCount: deals?.OpenCount ?? 0,
            OpenOpportunityValue: deals?.OpenValue ?? 0m,
            WonOpportunityCount: deals?.WonCount ?? 0,
            WonOpportunityValue: deals?.WonValue ?? 0m,
            LostOpportunityCount: deals?.LostCount ?? 0,
            OpenActivityCount: agenda?.OpenCount ?? 0,
            OverdueActivityCount: agenda?.OverdueCount ?? 0,
            NoteCount: await _ctx.Notes.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Company && x.EntityId == companyId, ct),
            AttachmentCount: await _ctx.AttachmentMetadata.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Company && x.EntityId == companyId, ct),

            LastInteractionAt: await _ctx.TimelineEvents.AsNoTracking()
                .Where(x => x.CompanyId == companyId ||
                    (x.SubjectType == TimelineEntityTypes.Company && x.SubjectId == companyId))
                .MaxAsync(x => (DateTime?)x.OccurredAt, ct),
            NextActivityAt: agenda?.NextAt);

        var contactList = await contacts

            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.Name)
            .Take(listSize)
            .Select(x => new OverviewContactDto(
                x.Id, x.Name, x.Title, x.Email, x.Phone, x.IsPrimary, x.OwnerUserId))
            .ToArrayAsync(ct);

        var openOpportunities = await ProjectOpportunities(
                opportunities.Where(x => x.Status == OpportunityStatus.Open)

                    .OrderBy(x => x.ExpectedCloseDate == null)
                    .ThenBy(x => x.ExpectedCloseDate)
                    .Take(listSize))
            .ToArrayAsync(ct);

        var closedOpportunities = await ProjectOpportunities(
                opportunities.Where(x => x.Status != OpportunityStatus.Open)
                    .OrderByDescending(x => x.WonAt ?? x.LostAt ?? x.UpdatedAt ?? x.CreatedAt)
                    .Take(listSize))
            .ToArrayAsync(ct);

        var upcomingActivities = await activities
            .Where(x => x.Status == ActivityStatus.Open)
            .OrderBy(x => x.DueAt == null)
            .ThenBy(x => x.DueAt)
            .Take(listSize)
            .Select(x => new OverviewActivityDto(
                x.Id, x.Type.ToString(), x.Subject, x.Status.ToString(), x.DueAt, x.OwnerUserId))
            .ToArrayAsync(ct);

        var leads = await _ctx.Leads.AsNoTracking()
            .Where(x => x.ConvertedCompanyId == companyId)
            .OrderByDescending(x => x.QualifiedAt ?? x.CreatedAt)
            .Take(listSize)
            .Select(x => new OverviewLeadDto(
                x.Id, x.Name, x.Email.Value, x.Status.ToString(), x.CreatedAt, x.QualifiedAt))
            .ToArrayAsync(ct);

        var opportunityIds = opportunities.Select(x => x.Id);

        var estimates = await _ctx.Estimates.AsNoTracking()
            .Where(x => opportunityIds.Contains(x.OpportunityId))
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .Take(listSize)
            .Select(x => new OverviewEstimateDto(
                x.Id, x.OpportunityId, x.Version, x.Status.ToString(), x.FinalPrice, x.Currency, x.CreatedAt))
            .ToArrayAsync(ct);

        var proposals = await _ctx.Proposals.AsNoTracking()
            .Where(x => opportunityIds.Contains(x.OpportunityId))
            .OrderByDescending(x => x.SentAt ?? x.UpdatedAt ?? x.CreatedAt)
            .Take(listSize)
            .Select(x => new OverviewProposalDto(
                x.Id, x.OpportunityId, x.Version, x.Status.ToString(), x.FinalPrice, x.Currency,
                x.SentAt, x.AcceptedAt, x.CreatedAt))
            .ToArrayAsync(ct);

        return new CompanyOverviewDto(
            company.Id,
            company.Name,
            company.TradeName,
            company.Cnpj,
            company.Website,
            company.Industry,
            company.SizeRange,
            company.Notes,
            company.IsArchived,
            company.CreatedAt,
            company.UpdatedAt,
            owner,
            metrics,
            contactList,
            openOpportunities,
            closedOpportunities,
            upcomingActivities,
            leads,
            estimates,
            proposals);
    }

    private IQueryable<OverviewOpportunityDto> ProjectOpportunities(IQueryable<Opportunity> query)
    {

        return from opportunity in query
               join stage in _ctx.OpportunityStages.AsNoTracking() on opportunity.StageId equals stage.Id into stages
               from stage in stages.DefaultIfEmpty()
               select new OverviewOpportunityDto(
                   opportunity.Id,
                   opportunity.Title,
                   opportunity.Status.ToString(),
                   opportunity.StageId,
                   stage == null ? null : stage.Name,
                   opportunity.ExpectedValue,
                   opportunity.Probability,
                   opportunity.ExpectedCloseDate,
                   opportunity.OwnerUserId,
                   opportunity.CreatedAt);
    }
}
