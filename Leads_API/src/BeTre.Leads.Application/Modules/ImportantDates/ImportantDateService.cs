using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.ImportantDates.Dtos;
using BeTre.Leads.Application.Modules.ImportantDates.Interfaces;
using BeTre.Leads.Domain.ImportantDates;

namespace BeTre.Leads.Application.Modules.ImportantDates;

public sealed class ImportantDateService : IImportantDateService
{
    private readonly IImportantDateRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly Func<Guid?> _currentUserId;

    public ImportantDateService(
        IImportantDateRepository repo,
        IUnitOfWork uow,
        Func<Guid?> currentUserId)
    {
        _repo = repo;
        _uow = uow;
        _currentUserId = currentUserId;
    }

    public async Task<IReadOnlyCollection<ImportantDateDto>> ListForContactAsync(
        Guid contactId,
        CancellationToken ct) =>
        (await _repo.ListForContactAsync(contactId, ct)).Select(ToDto).ToList();

    public async Task<IReadOnlyCollection<ImportantDateDto>> ListForCompanyAsync(
        Guid companyId,
        CancellationToken ct) =>
        (await _repo.ListForCompanyAsync(companyId, ct)).Select(ToDto).ToList();

    public async Task<ImportantDateDto?> AddToContactAsync(
        Guid contactId,
        ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _repo.ContactExistsAsync(contactId, ct)) return null;

        var record = ImportantDate.ForContact(
            contactId,
            request.type,
            PartialDate.Create(request.day, request.month, request.year),
            request.label,
            request.source,
            _currentUserId());

        await _repo.AddAsync(record, ct);
        await _uow.CommitAsync(ct);

        return ToDto(record);
    }

    public async Task<ImportantDateDto?> AddToCompanyAsync(
        Guid companyId,
        ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!await _repo.CompanyExistsAsync(companyId, ct)) return null;

        var record = ImportantDate.ForCompany(
            companyId,
            request.type,
            PartialDate.Create(request.day, request.month, request.year),
            request.label,
            request.source,
            _currentUserId());

        await _repo.AddAsync(record, ct);
        await _uow.CommitAsync(ct);

        return ToDto(record);
    }

    public async Task<ImportantDateDto?> UpdateAsync(
        Guid id,
        ImportantDateUpsertRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var record = await _repo.GetAsync(id, ct);
        if (record is null) return null;

        record.Update(
            PartialDate.Create(request.day, request.month, request.year),
            request.label,
            request.source);

        await _uow.CommitAsync(ct);
        return ToDto(record);
    }

    public async Task<bool> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var record = await _repo.GetAsync(id, ct);
        if (record is null) return false;

        record.Deactivate();
        await _uow.CommitAsync(ct);
        return true;
    }

    public async Task<bool> ReactivateAsync(Guid id, CancellationToken ct)
    {
        var record = await _repo.GetAsync(id, ct);
        if (record is null) return false;

        record.Activate();
        await _uow.CommitAsync(ct);
        return true;
    }

    private static ImportantDateDto ToDto(ImportantDate record) =>
        new(
            record.Id,
            record.ContactId,
            record.CompanyId,
            record.Type,
            record.Day,
            record.Month,
            record.Year,
            record.Label,
            record.Source,
            record.IsActive,
            record.Date.NextOccurrence(DateOnly.FromDateTime(DateTime.UtcNow)),
            record.CreatedAt,
            record.UpdatedAt);
}
