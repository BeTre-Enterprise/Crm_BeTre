using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Estimates.Dtos;

namespace BeTre.Leads.Application.Modules.Estimates.Interfaces;

public interface IEstimateService
{
    Task<PagedResult<EstimateDto>> SearchAsync(EstimateListRequest request, CancellationToken ct);
    Task<EstimateDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EstimateDetailsDto> CreateAsync(Guid opportunityId, EstimateUpsertRequest request, CancellationToken ct);
    Task<EstimateDetailsDto?> UpdateAsync(Guid id, EstimateUpsertRequest request, CancellationToken ct);
    Task<EstimateDetailsDto?> ApproveAsync(Guid id, EstimateApproveRequest? request, CancellationToken ct);
    Task<EstimateDetailsDto?> ReorderLinesAsync(Guid id, EstimateReorderLinesRequest request, CancellationToken ct);
    Task<EstimateDetailsDto?> CloneAsync(Guid id, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
