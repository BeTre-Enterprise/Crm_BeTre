using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Domain.RateCard;

namespace BeTre.Leads.Application.Modules.RateCard.Interfaces;

public interface ILaborRoleRepository
{
    Task AddAsync(LaborRole role, CancellationToken ct);
    Task<PagedResult<LaborRoleDto>> SearchAsync(LaborRoleListRequest request, CancellationToken ct);
    Task<LaborRole?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<LaborRoleDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(LaborRole role);
}
