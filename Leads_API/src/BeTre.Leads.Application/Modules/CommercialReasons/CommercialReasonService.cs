using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialReasons.Dtos;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Domain.Shared.References;
using FluentValidation;
using FluentValidation.Results;

namespace BeTre.Leads.Application.Modules.CommercialReasons;

public sealed class CommercialReasonService<T> : ICommercialReasonService<T> where T : CommercialReason
{
    private readonly ICommercialReasonRepository<T> _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<CommercialReasonCreateRequest> _createValidator;
    private readonly IValidator<CommercialReasonUpdateRequest> _updateValidator;
    private readonly Func<string, string, string?, int, T> _factory;
    private readonly string _entityType;

    public CommercialReasonService(
        ICommercialReasonRepository<T> repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<CommercialReasonCreateRequest> createValidator,
        IValidator<CommercialReasonUpdateRequest> updateValidator,
        Func<string, string, string?, int, T> factory)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _factory = factory;
        _entityType = typeof(T).Name;
    }

    public Task<IReadOnlyCollection<CommercialReasonDto>> ListAsync(bool activeOnly, CancellationToken ct) =>
        _repo.ListAsync(activeOnly, ct);

    public async Task<CommercialReasonDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var reason = await _repo.GetByIdAsync(id, tracking: false, ct);
        return reason is null ? null : Map(reason);
    }

    public async Task<CommercialReasonDto> CreateAsync(CommercialReasonCreateRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var code = ReferenceCode.Normalize(request.code);

        if (await _repo.CodeExistsAsync(code, exceptId: null, ct))
            throw FieldValidation("code", "Ja existe um motivo com este codigo.");

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: null, ct))
            throw FieldValidation("name", "Ja existe um motivo com este nome.");

        var reason = _factory(request.code, request.name, request.description, request.sortOrder);

        await _repo.AddAsync(reason, ct);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialReasonCreate, reason.Id, null, Map(reason), ct);

        return Map(reason);
    }

    public async Task<CommercialReasonDto?> UpdateAsync(Guid id, CommercialReasonUpdateRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var reason = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (reason is null)
            return null;

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: id, ct))
            throw FieldValidation("name", "Ja existe um motivo com este nome.");

        var oldValues = Map(reason);
        reason.Update(request.name, request.description, request.sortOrder);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialReasonUpdate, id, oldValues, Map(reason), ct);

        return Map(reason);
    }

    public async Task<CommercialReasonDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var reason = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (reason is null)
            return null;

        var oldValues = Map(reason);
        reason.Deactivate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialReasonDeactivate, id, oldValues, Map(reason), ct);

        return Map(reason);
    }

    public async Task<CommercialReasonDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var reason = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (reason is null)
            return null;

        var oldValues = Map(reason);
        reason.Activate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialReasonActivate, id, oldValues, Map(reason), ct);

        return Map(reason);
    }

    public async Task<bool> DeleteAsync(Guid id, string? deleteReason, CancellationToken ct)
    {
        var reason = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (reason is null)
            return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete(_entityType);
        ReferenceCatalogGuard.EnsureNotFallback(reason.Code == CommercialReasonSeeds.FallbackCode, "motivos");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));
        var trimmed = ReferenceCatalogGuard.RequireReason(deleteReason);

        var deleted = Map(reason);
        _repo.Remove(reason);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialReasonDelete, id, deleted, deleted, ct, trimmed);

        return true;
    }

    private static ValidationException FieldValidation(string propertyName, string message) =>
        new(new[] { new ValidationFailure(propertyName, message) });

    private async Task WriteAuditAsync(
        string action,
        Guid id,
        object? oldValues,
        object newValues,
        CancellationToken ct,
        string? deleteReason = null)
    {

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: _entityType,
            EntityId: id.ToString(),
            OldValuesJson: oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(newValues),
            MetadataJson: deleteReason is null ? null : JsonSerializer.Serialize(new { reason = deleteReason })), ct);
    }

    private static CommercialReasonDto Map(CommercialReason reason) => new(
        reason.Id,
        reason.Code,
        reason.Name,
        reason.Description,
        reason.SortOrder,
        reason.IsActive,
        reason.CreatedAt,
        reason.UpdatedAt);
}
