namespace BeTre.Leads.Application.Modules.Opportunities.Stakeholders;

public interface IOpportunityStakeholderService
{
    Task<IReadOnlyCollection<OpportunityStakeholderDto>?> ListAsync(Guid opportunityId, CancellationToken ct);
    Task<OpportunityStakeholderDto?> AddAsync(Guid opportunityId, OpportunityStakeholderUpsertRequest request, CancellationToken ct);
    Task<OpportunityStakeholderDto?> UpdateAsync(Guid opportunityId, Guid stakeholderId, OpportunityStakeholderUpsertRequest request, CancellationToken ct);
    Task<bool> RemoveAsync(Guid opportunityId, Guid stakeholderId, CancellationToken ct);
}
