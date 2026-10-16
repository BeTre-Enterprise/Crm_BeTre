using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.CommercialSources.Dtos;
using BeTre.Leads.Domain.CommercialSources;

namespace BeTre.Leads.Application.Modules.CommercialSources.Interfaces;

public interface ICommercialSourceRepository
{
    Task<IReadOnlyCollection<CommercialSourceDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<CommercialSource?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);
    Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct);
    Task AddAsync(CommercialSource source, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(CommercialSource source);
}
