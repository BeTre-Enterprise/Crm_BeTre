using BeTre.Leads.Domain.Opportunities.Terms;

namespace BeTre.Leads.Application.Modules.Opportunities.Terms;

public interface IOpportunityTermRepository
{
    Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct);

    Task<decimal?> ProbabilityAsync(Guid opportunityId, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityTerm>> ListAsync(Guid opportunityId, CancellationToken ct);
    Task<OpportunityTerm?> GetAsync(Guid opportunityId, Guid termId, CancellationToken ct);
    Task AddAsync(OpportunityTerm term, CancellationToken ct);
    Task RemoveAsync(OpportunityTerm term, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
