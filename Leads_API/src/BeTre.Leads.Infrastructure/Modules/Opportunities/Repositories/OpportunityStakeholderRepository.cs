using BeTre.Leads.Application.Modules.Opportunities.Stakeholders;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Stakeholders;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;

public sealed class OpportunityStakeholderRepository : IOpportunityStakeholderRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityStakeholderRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task<Opportunity?> GetOpportunityAsync(Guid opportunityId, CancellationToken ct) =>
        _ctx.Opportunities.FirstOrDefaultAsync(x => x.Id == opportunityId, ct);

    public Task<bool> ContactBelongsToCompanyAsync(Guid contactId, Guid companyId, CancellationToken ct) =>
        _ctx.Contacts.AsNoTracking().AnyAsync(x => x.Id == contactId && x.CompanyId == companyId, ct);

    public async Task<IReadOnlyCollection<OpportunityStakeholderDto>> ListAsync(Guid opportunityId, CancellationToken ct) =>
        await Query(opportunityId)
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.ContactName)
            .ToListAsync(ct);

    public async Task<OpportunityStakeholderDto?> GetDtoAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct) =>
        await Query(opportunityId).FirstOrDefaultAsync(x => x.Id == stakeholderId, ct);

    public async Task<IReadOnlyCollection<OpportunityStakeholder>> TrackedListAsync(Guid opportunityId, CancellationToken ct) =>
        await _ctx.OpportunityStakeholders.Where(x => x.OpportunityId == opportunityId).ToListAsync(ct);

    public Task<OpportunityStakeholder?> GetAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct) =>
        _ctx.OpportunityStakeholders
            .FirstOrDefaultAsync(x => x.Id == stakeholderId && x.OpportunityId == opportunityId, ct);

    public Task AddAsync(OpportunityStakeholder stakeholder, CancellationToken ct)
    {
        if (stakeholder is null) throw new ArgumentNullException(nameof(stakeholder));
        return _ctx.OpportunityStakeholders.AddAsync(stakeholder, ct).AsTask();
    }

    public Task RemoveAsync(OpportunityStakeholder stakeholder, CancellationToken ct)
    {
        if (stakeholder is null) throw new ArgumentNullException(nameof(stakeholder));
        _ctx.OpportunityStakeholders.Remove(stakeholder);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) => _ctx.SaveChangesAsync(ct);

    private IQueryable<OpportunityStakeholderDto> Query(Guid opportunityId) =>
        from stakeholder in _ctx.OpportunityStakeholders.AsNoTracking()
        join contact in _ctx.Contacts.AsNoTracking().IgnoreQueryFilters()
            on stakeholder.ContactId equals contact.Id
        where stakeholder.OpportunityId == opportunityId
        select new OpportunityStakeholderDto(
            stakeholder.Id,
            stakeholder.OpportunityId,
            stakeholder.ContactId,
            contact.Name,
            contact.Title,
            contact.Email,
            contact.Phone,
            stakeholder.Role,
            stakeholder.IsPrimary,
            stakeholder.Notes,
            stakeholder.CreatedAt,
            stakeholder.UpdatedAt);
}
