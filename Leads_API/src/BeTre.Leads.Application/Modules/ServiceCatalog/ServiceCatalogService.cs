using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.ServiceCatalog.Dtos;
using BeTre.Leads.Application.Modules.ServiceCatalog.Interfaces;
using BeTre.Leads.Domain.ServiceCatalog;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.ServiceCatalog;

public sealed class ServiceCatalogService : IServiceCatalogService
{
    private readonly IServiceCatalogRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<ServiceCatalogUpsertRequest> _validator;

    public ServiceCatalogService(
        IServiceCatalogRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<ServiceCatalogUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<PagedResult<ServiceCatalogItemDto>> SearchAsync(ServiceCatalogListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<ServiceCatalogItemDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<ServiceCatalogItemDto> CreateAsync(ServiceCatalogUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: null, ct);

        var item = ServiceCatalogItem.Create(
            request.code,
            request.name,
            request.category,
            request.description,
            request.defaultUnit,
            request.tags);

        await _repo.AddAsync(item, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(item.Id, ct) ?? Map(item);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ServiceCatalogCreate,
            EntityType: "ServiceCatalogItem",
            EntityId: item.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<ServiceCatalogItemDto?> UpdateAsync(Guid id, ServiceCatalogUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: id, ct);

        var item = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (item is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(item));
        item.Update(
            request.code,
            request.name,
            request.category,
            request.description,
            request.defaultUnit,
            request.tags);

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(item);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ServiceCatalogUpdate,
            EntityType: "ServiceCatalogItem",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<ServiceCatalogItemDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (item is null)
            return null;

        var oldActive = item.IsActive;
        item.Deactivate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(item);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ServiceCatalogDeactivate,
            EntityType: "ServiceCatalogItem",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isActive = oldActive }),
            NewValuesJson: JsonSerializer.Serialize(new { item.IsActive })), ct);

        return dto;
    }

    public async Task<ServiceCatalogItemDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (item is null)
            return null;

        var oldActive = item.IsActive;
        item.Activate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(item);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ServiceCatalogActivate,
            EntityType: "ServiceCatalogItem",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isActive = oldActive }),
            NewValuesJson: JsonSerializer.Serialize(new { item.IsActive })), ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (item is null)
            return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete("ServiceCatalogItem");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));
        var trimmed = ReferenceCatalogGuard.RequireReason(reason);

        var deleted = Map(item);
        _repo.Remove(item);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ServiceCatalogDelete,
            EntityType: "ServiceCatalogItem",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(deleted),
            MetadataJson: JsonSerializer.Serialize(new { reason = trimmed })), ct);

        return true;
    }

    private async Task ValidateAsync(ServiceCatalogUpsertRequest request, Guid? exceptId, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var normalizedCode = ServiceCatalogItem.NormalizeCode(request.code);
        if (await _repo.CodeExistsAsync(normalizedCode, exceptId, ct))
            throw new ValidationException("Code ja cadastrado.");
    }

    private static ServiceCatalogItemDto Map(ServiceCatalogItem item)
    {
        return new ServiceCatalogItemDto(
            item.Id,
            item.Code,
            item.Name,
            item.Category,
            item.Description,
            item.DefaultUnit,
            item.IsActive,
            item.Tags,
            item.CreatedAt,
            item.UpdatedAt);
    }
}
