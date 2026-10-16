using BeTre.Leads.Application.Modules.Opportunities.Terms;
using BeTre.Leads.Domain.Opportunities.Terms;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Opportunities.Repositories;

public sealed class OpportunityTermRepository : IOpportunityTermRepository
{
    private readonly LeadsDbContext _ctx;

    public OpportunityTermRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct) =>
        _ctx.Opportunities.AsNoTracking().AnyAsync(x => x.Id == opportunityId && !x.IsDeleted, ct);

    public Task<decimal?> ProbabilityAsync(Guid opportunityId, CancellationToken ct) =>
        _ctx.Opportunities.AsNoTracking()
            .Where(x => x.Id == opportunityId)
            .Select(x => x.Probability)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyCollection<OpportunityTerm>> ListAsync(Guid opportunityId, CancellationToken ct) =>
        await _ctx.OpportunityTerms
            .AsNoTracking()
            .Where(x => x.OpportunityId == opportunityId)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public Task<OpportunityTerm?> GetAsync(Guid opportunityId, Guid termId, CancellationToken ct) =>
        _ctx.OpportunityTerms.FirstOrDefaultAsync(x => x.Id == termId && x.OpportunityId == opportunityId, ct);

    public Task AddAsync(OpportunityTerm term, CancellationToken ct)
    {
        if (term is null) throw new ArgumentNullException(nameof(term));
        return _ctx.OpportunityTerms.AddAsync(term, ct).AsTask();
    }

    public Task RemoveAsync(OpportunityTerm term, CancellationToken ct)
    {
        if (term is null) throw new ArgumentNullException(nameof(term));
        _ctx.OpportunityTerms.Remove(term);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) => _ctx.SaveChangesAsync(ct);
}
