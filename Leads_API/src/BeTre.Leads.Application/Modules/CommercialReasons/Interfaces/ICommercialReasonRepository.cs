using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Domain.CommercialReasons;

namespace BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;

public interface ICommercialReasonRepository<T> where T : CommercialReason
{
    Task<IReadOnlyCollection<CommercialReasonDto>> ListAsync(bool activeOnly, CancellationToken ct);
    Task<T?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<Guid?> GetIdByCodeAsync(string code, CancellationToken ct);
    Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken ct);
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);
    Task<bool> ActiveExistsAsync(Guid id, CancellationToken ct);
    Task AddAsync(T reason, CancellationToken ct);

    Task<IReadOnlyCollection<ReferenceUsage>> CountUsagesAsync(Guid id, CancellationToken ct);

    void Remove(T reason);
}
