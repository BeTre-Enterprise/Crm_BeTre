using BeTre.Leads.Application.Modules.Opportunities.Dtos;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityStageService
{
    Task<IReadOnlyCollection<OpportunityStageDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<OpportunityStageDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<OpportunityStageDto> CreateAsync(OpportunityStageRequest request, CancellationToken ct);
    Task<OpportunityStageDto?> UpdateAsync(Guid id, OpportunityStageRequest request, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStageDto>> ReorderAsync(ReorderOpportunityStagesRequest request, CancellationToken ct);
    Task<OpportunityStageDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct);
    Task<OpportunityStageDto?> DeactivateAsync(Guid id, CancellationToken ct);
}
