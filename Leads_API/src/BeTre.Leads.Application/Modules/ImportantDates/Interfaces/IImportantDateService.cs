using BeTre.Leads.Application.Modules.ImportantDates.Dtos;

namespace BeTre.Leads.Application.Modules.ImportantDates.Interfaces;

public interface IImportantDateService
{
    Task<IReadOnlyCollection<ImportantDateDto>> ListForContactAsync(Guid contactId, CancellationToken ct);

    Task<IReadOnlyCollection<ImportantDateDto>> ListForCompanyAsync(Guid companyId, CancellationToken ct);

    Task<ImportantDateDto?> AddToContactAsync(Guid contactId, ImportantDateUpsertRequest request, CancellationToken ct);

    Task<ImportantDateDto?> AddToCompanyAsync(Guid companyId, ImportantDateUpsertRequest request, CancellationToken ct);

    Task<ImportantDateDto?> UpdateAsync(Guid id, ImportantDateUpsertRequest request, CancellationToken ct);

    Task<bool> DeactivateAsync(Guid id, CancellationToken ct);

    Task<bool> ReactivateAsync(Guid id, CancellationToken ct);
}
