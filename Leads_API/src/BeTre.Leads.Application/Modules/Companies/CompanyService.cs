using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Companies.Dtos;
using BeTre.Leads.Application.Modules.Companies.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Companies;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Companies;

public sealed class CompanyService : ICompanyService
{
    private readonly ICompanyRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly IValidator<CompanyUpsertRequest> _validator;

    public CompanyService(
        ICompanyRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        IValidator<CompanyUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _validator = validator;
    }

    public Task<PagedResult<CompanyDto>> SearchAsync(CompanyListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public async Task<CompanyDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var company = await _repo.GetByIdAsync(id, tracking: false, ct);
        return company is null ? null : Map(company);
    }

    public async Task<CompanyDto> CreateAsync(CompanyUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: null, ct);

        var company = Company.Create(
            request.name,
            request.tradeName,
            request.cnpj,
            request.website,
            request.industry,
            request.sizeRange,
            request.notes,
            request.ownerUserId);

        await _repo.AddAsync(company, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.CompanyCreate,
            EntityType: "Company",
            EntityId: company.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(Map(company))), ct);

        await RecordAsync(company.Id, TimelineEventTypes.CompanyCreated, "Empresa criada",
            company.Name, "created", ct);

        return Map(company);
    }

    public async Task<CompanyDto?> UpdateAsync(Guid id, CompanyUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: id, ct);

        var company = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (company is null)
            return null;

        ConcurrencyGuard.EnsureMatches(request.rowVersion, company.RowVersion);

        var oldValues = JsonSerializer.Serialize(Map(company));

        company.Update(
            request.name,
            request.tradeName,
            request.cnpj,
            request.website,
            request.industry,
            request.sizeRange,
            request.notes,
            request.ownerUserId);

        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.CompanyUpdate,
            EntityType: "Company",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(Map(company))), ct);

        return Map(company);
    }

    public async Task<CompanyDto?> ArchiveAsync(Guid id, CancellationToken ct)
    {
        var company = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (company is null)
            return null;

        var oldArchived = company.IsArchived;
        company.Archive();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.CompanyArchive,
            EntityType: "Company",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isArchived = oldArchived }),
            NewValuesJson: JsonSerializer.Serialize(new { company.IsArchived })), ct);

        await RecordAsync(id, TimelineEventTypes.CompanyArchived, "Empresa arquivada",
            company.Name, $"archived:{DateTime.UtcNow:O}", ct);

        return Map(company);
    }

    public async Task<CompanyDto?> UnarchiveAsync(Guid id, CancellationToken ct)
    {
        var company = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (company is null)
            return null;

        var oldArchived = company.IsArchived;
        company.Unarchive();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.CompanyUnarchive,
            EntityType: "Company",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isArchived = oldArchived }),
            NewValuesJson: JsonSerializer.Serialize(new { company.IsArchived })), ct);

        await RecordAsync(id, TimelineEventTypes.CompanyUnarchived, "Empresa reativada",
            company.Name, $"unarchived:{DateTime.UtcNow:O}", ct);

        return Map(company);
    }

    private async Task ValidateAsync(CompanyUpsertRequest request, Guid? exceptId, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        if (request.ownerUserId is Guid ownerUserId && !await _repo.UserExistsAsync(ownerUserId, ct))
            throw new ValidationException("OwnerUserId não encontrado.");

        var normalizedCnpj = Company.NormalizeCnpj(request.cnpj);
        if (normalizedCnpj is not null && await _repo.CnpjExistsAsync(normalizedCnpj, exceptId, ct))
            throw new ValidationException("CNPJ já cadastrado.");
    }

    private static CompanyDto Map(Company company)
    {
        return new CompanyDto(
            company.Id,
            company.Name,
            company.TradeName,
            company.Cnpj,
            company.Website,
            company.Industry,
            company.SizeRange,
            company.Notes,
            company.OwnerUserId,
            company.CreatedAt,
            company.UpdatedAt,
            company.IsArchived,
            company.RowVersion);
    }

    private Task RecordAsync(Guid companyId, string type, string title, string? summary, string stage, CancellationToken ct)
    {
        return _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Company,
            companyId,
            type,
            title,
            Summary: summary,
            CompanyId: companyId,
            SourceEventId: $"company-{stage}:{companyId}"), ct);
    }

}
