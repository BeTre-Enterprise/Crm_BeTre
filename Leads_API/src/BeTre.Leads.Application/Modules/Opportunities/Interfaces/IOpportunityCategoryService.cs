using BeTre.Leads.Application.Modules.Opportunities.Dtos;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityCategoryService
{
    Task<IReadOnlyCollection<OpportunityCategoryDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<OpportunityCategoryDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<OpportunityCategoryDto> CreateAsync(OpportunityCategoryRequest request, CancellationToken ct);
    Task<OpportunityCategoryDto?> UpdateAsync(Guid id, OpportunityCategoryRequest request, CancellationToken ct);
    Task<OpportunityCategoryDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<OpportunityCategoryDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct);
}
