using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;
using BeTre.Leads.Domain.Activities;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Overview.Repositories;

public sealed class ContactOverviewRepository : IContactOverviewRepository
{
    private readonly LeadsDbContext _ctx;

    public ContactOverviewRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public async Task<ContactOverviewDto?> GetAsync(Guid contactId, int listSize, CancellationToken ct)
    {
        var contact = await _ctx.Contacts.AsNoTracking()
            .Where(x => x.Id == contactId)
            .Select(x => new
            {
                x.Id,
                x.CompanyId,
                x.Name,
                x.Title,
                x.Email,
                x.Phone,
                x.WhatsApp,
                x.IsPrimary,
                x.Notes,
                x.CreatedAt,
                x.UpdatedAt,
                x.OwnerUserId
            })
            .SingleOrDefaultAsync(ct);

        if (contact is null)
            return null;

        var company = await _ctx.Companies.AsNoTracking()
            .Where(x => x.Id == contact.CompanyId)
            .Select(x => new ContactCompanyDto(x.Id, x.Name, x.TradeName, x.IsArchived))
            .SingleOrDefaultAsync(ct);

        if (company is null)
            return null;

        var owner = contact.OwnerUserId is not { } ownerId
            ? null
            : await _ctx.Users.AsNoTracking()
                .Where(x => x.Id == ownerId)
                .Select(x => new OverviewPersonDto(x.Id, x.Name, x.Email))
                .SingleOrDefaultAsync(ct);

        var activities = _ctx.Activities.AsNoTracking().Where(x => x.ContactId == contactId);

        var opportunityIdsFromActivities = activities
            .Where(x => x.OpportunityId != null)
            .Select(x => x.OpportunityId!.Value);

        var opportunities = _ctx.Opportunities.AsNoTracking()
            .Where(x => x.PrimaryContactId == contactId || opportunityIdsFromActivities.Contains(x.Id));

        var now = DateTime.UtcNow;

        var deals = await opportunities
            .GroupBy(_ => 1)
            .Select(g => new
            {
                OpenCount = g.Count(x => x.Status == OpportunityStatus.Open),
                OpenValue = g.Sum(x => x.Status == OpportunityStatus.Open ? x.ExpectedValue ?? 0m : 0m),
                WonCount = g.Count(x => x.Status == OpportunityStatus.Won),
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

        var metrics = new ContactMetricsDto(
            OpenOpportunityCount: deals?.OpenCount ?? 0,
            OpenOpportunityValue: deals?.OpenValue ?? 0m,
            WonOpportunityCount: deals?.WonCount ?? 0,
            OpenActivityCount: agenda?.OpenCount ?? 0,
            OverdueActivityCount: agenda?.OverdueCount ?? 0,
            NoteCount: await _ctx.Notes.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Contact && x.EntityId == contactId, ct),
            AttachmentCount: await _ctx.AttachmentMetadata.AsNoTracking()
                .CountAsync(x => x.EntityType == TimelineEntityTypes.Contact && x.EntityId == contactId, ct),
            LastInteractionAt: await _ctx.TimelineEvents.AsNoTracking()
                .Where(x => x.ContactId == contactId ||
                    (x.SubjectType == TimelineEntityTypes.Contact && x.SubjectId == contactId))
                .MaxAsync(x => (DateTime?)x.OccurredAt, ct),
            NextActivityAt: agenda?.NextAt);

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
            .Where(x => x.ConvertedContactId == contactId)
            .OrderByDescending(x => x.QualifiedAt ?? x.CreatedAt)
            .Take(listSize)
            .Select(x => new OverviewLeadDto(
                x.Id, x.Name, x.Email.Value, x.Status.ToString(), x.CreatedAt, x.QualifiedAt))
            .ToArrayAsync(ct);

        return new ContactOverviewDto(
            contact.Id,
            contact.Name,
            contact.Title,
            contact.Email,
            contact.Phone,
            contact.WhatsApp,
            contact.IsPrimary,
            contact.Notes,
            contact.CreatedAt,
            contact.UpdatedAt,
            company,
            owner,
            metrics,
            openOpportunities,
            closedOpportunities,
            upcomingActivities,
            leads);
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
