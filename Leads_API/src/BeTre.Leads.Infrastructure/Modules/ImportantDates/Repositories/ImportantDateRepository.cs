using BeTre.Leads.Application.Modules.ImportantDates.Interfaces;
using BeTre.Leads.Domain.ImportantDates;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.ImportantDates.Repositories;

public sealed class ImportantDateRepository : IImportantDateRepository
{
    private readonly LeadsDbContext _db;

    public ImportantDateRepository(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ImportantDate>> ListForContactAsync(
        Guid contactId,
        CancellationToken ct) =>
        await _db.ImportantDates
            .Where(x => x.ContactId == contactId)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Month)
            .ThenBy(x => x.Day)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ImportantDate>> ListForCompanyAsync(
        Guid companyId,
        CancellationToken ct) =>
        await _db.ImportantDates
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Month)
            .ThenBy(x => x.Day)
            .ToListAsync(ct);

    public Task<ImportantDate?> GetAsync(Guid id, CancellationToken ct) =>
        _db.ImportantDates.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> ContactExistsAsync(Guid contactId, CancellationToken ct) =>
        _db.Contacts.AsNoTracking().AnyAsync(x => x.Id == contactId, ct);

    public Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct) =>
        _db.Companies.AsNoTracking().AnyAsync(x => x.Id == companyId, ct);

    public async Task AddAsync(ImportantDate record, CancellationToken ct) =>
        await _db.ImportantDates.AddAsync(record, ct);
}
