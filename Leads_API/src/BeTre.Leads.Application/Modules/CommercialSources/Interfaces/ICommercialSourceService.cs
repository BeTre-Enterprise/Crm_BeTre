using BeTre.Leads.Application.Modules.CommercialSources.Dtos;

namespace BeTre.Leads.Application.Modules.CommercialSources.Interfaces;

public interface ICommercialSourceService
{
    Task<IReadOnlyCollection<CommercialSourceDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<CommercialSourceDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CommercialSourceDto> CreateAsync(CommercialSourceCreateRequest request, CancellationToken ct);
    Task<CommercialSourceDto?> UpdateAsync(Guid id, CommercialSourceUpdateRequest request, CancellationToken ct);
    Task<CommercialSourceDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<CommercialSourceDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct);
}
