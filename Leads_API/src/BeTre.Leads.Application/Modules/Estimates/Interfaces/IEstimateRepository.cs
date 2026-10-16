using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Domain.Estimates;

namespace BeTre.Leads.Application.Modules.Estimates.Interfaces;

public interface IEstimateRepository
{
    Task AddAsync(Estimate estimate, CancellationToken ct);
    Task<PagedResult<EstimateDto>> SearchAsync(EstimateListRequest request, CancellationToken ct);
    Task<Estimate?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<EstimateDetailsDto?> GetDetailsByIdAsync(Guid id, CancellationToken ct);
    Task<int> GetNextVersionAsync(Guid opportunityId, CancellationToken ct);
    Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct);

    Task<(Guid? CompanyId, Guid? ContactId)> GetOpportunityContextAsync(Guid opportunityId, CancellationToken ct);

    Task<IReadOnlyCollection<Guid>> GetUnavailableLaborRoleIdsAsync(
        IReadOnlyCollection<Guid> laborRoleIds,
        CancellationToken ct);
    void RemoveChildren(Estimate estimate);
    void ClearTracking();
    void MarkChildrenAdded(Estimate estimate);
}
