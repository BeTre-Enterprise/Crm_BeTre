using BeTre.Leads.Domain.ImportantDates;

namespace BeTre.Leads.Application.Modules.ImportantDates.Interfaces;

public interface IImportantDateRepository
{
    Task<IReadOnlyList<ImportantDate>> ListForContactAsync(Guid contactId, CancellationToken ct);

    Task<IReadOnlyList<ImportantDate>> ListForCompanyAsync(Guid companyId, CancellationToken ct);

    Task<ImportantDate?> GetAsync(Guid id, CancellationToken ct);

    Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct);

    Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct);

    Task AddAsync(ImportantDate record, CancellationToken ct);
}
