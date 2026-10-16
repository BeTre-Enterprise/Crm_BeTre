using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Opportunities.Stakeholders;

namespace BeTre.Leads.Application.Modules.Opportunities.Stakeholders;

public interface IOpportunityStakeholderRepository
{
    Task<Opportunity?> GetOpportunityAsync(Guid opportunityId, CancellationToken ct);
    Task<bool> ContactBelongsToCompanyAsync(Guid contactId, Guid companyId, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStakeholderDto>> ListAsync(Guid opportunityId, CancellationToken ct);
    Task<OpportunityStakeholderDto?> GetDtoAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStakeholder>> TrackedListAsync(Guid opportunityId, CancellationToken ct);
    Task<OpportunityStakeholder?> GetAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct);
    Task AddAsync(OpportunityStakeholder stakeholder, CancellationToken ct);
    Task RemoveAsync(OpportunityStakeholder stakeholder, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
