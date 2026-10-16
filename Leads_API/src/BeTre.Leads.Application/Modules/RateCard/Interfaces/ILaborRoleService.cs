using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.RateCard.Dtos;

namespace BeTre.Leads.Application.Modules.RateCard.Interfaces;

public interface ILaborRoleService
{
    Task<PagedResult<LaborRoleDto>> SearchAsync(LaborRoleListRequest request, CancellationToken ct);
    Task<LaborRoleDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<LaborRoleDto> CreateAsync(LaborRoleUpsertRequest request, CancellationToken ct);
    Task<LaborRoleDto?> UpdateAsync(Guid id, LaborRoleUpsertRequest request, CancellationToken ct);
    Task<LaborRoleDto?> DeactivateAsync(Guid id, CancellationToken ct);
    Task<LaborRoleDto?> ActivateAsync(Guid id, CancellationToken ct);

    Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct);
}
