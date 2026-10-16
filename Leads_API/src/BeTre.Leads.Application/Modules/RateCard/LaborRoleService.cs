using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.RateCard.Dtos;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Application.Modules.RateCard.Interfaces;
using BeTre.Leads.Domain.RateCard;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.RateCard;

public sealed class LaborRoleService : ILaborRoleService
{
    private readonly ILaborRoleRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<LaborRoleUpsertRequest> _validator;

    public LaborRoleService(
        ILaborRoleRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<LaborRoleUpsertRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<PagedResult<LaborRoleDto>> SearchAsync(LaborRoleListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<LaborRoleDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<LaborRoleDto> CreateAsync(LaborRoleUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: null, ct);

        var role = LaborRole.Create(request.name, request.level, request.description);
        await _repo.AddAsync(role, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(role.Id, ct) ?? Map(role);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LaborRoleCreate,
            EntityType: "LaborRole",
            EntityId: role.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<LaborRoleDto?> UpdateAsync(Guid id, LaborRoleUpsertRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, exceptId: id, ct);

        var role = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (role is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(role));
        role.Update(request.name, request.level, request.description);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(role);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LaborRoleUpdate,
            EntityType: "LaborRole",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<LaborRoleDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var role = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (role is null)
            return null;

        var oldActive = role.IsActive;
        role.Deactivate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(role);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LaborRoleDeactivate,
            EntityType: "LaborRole",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isActive = oldActive }),
            NewValuesJson: JsonSerializer.Serialize(new { role.IsActive })), ct);

        return dto;
    }

    public async Task<LaborRoleDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var role = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (role is null)
            return null;

        var oldActive = role.IsActive;
        role.Activate();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(role);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LaborRoleActivate,
            EntityType: "LaborRole",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { isActive = oldActive }),
            NewValuesJson: JsonSerializer.Serialize(new { role.IsActive })), ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var role = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (role is null)
            return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete("LaborRole");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));
        var trimmed = ReferenceCatalogGuard.RequireReason(reason);

        var deleted = Map(role);
        _repo.Remove(role);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.LaborRoleDelete,
            EntityType: "LaborRole",
            EntityId: id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(deleted),
            MetadataJson: JsonSerializer.Serialize(new { reason = trimmed })), ct);

        return true;
    }

    private async Task ValidateAsync(LaborRoleUpsertRequest request, Guid? exceptId, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        var normalizedName = request.name.Trim();
        if (await _repo.NameExistsAsync(normalizedName, exceptId, ct))
            throw new ValidationException("Name ja cadastrado.");
    }

    private static LaborRoleDto Map(LaborRole role)
    {
        return new LaborRoleDto(
            role.Id,
            role.Name,
            role.Level,
            role.Description,
            role.IsActive,
            role.CreatedAt,
            role.UpdatedAt);
    }
}
