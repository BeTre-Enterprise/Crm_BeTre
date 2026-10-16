using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Domain.CommercialReasons;

namespace BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;

public interface ICommercialReasonService<T> where T : CommercialReason
{
    Task<IReadOnlyCollection<CommercialReasonDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<CommercialReasonDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CommercialReasonDto> CreateAsync(CommercialReasonCreateRequest request, CancellationToken ct);
    Task<CommercialReasonDto?> UpdateAsync(Guid id, CommercialReasonUpdateRequest request, CancellationToken ct);
    Task<CommercialReasonDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<CommercialReasonDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? deleteReason, CancellationToken ct);
}
