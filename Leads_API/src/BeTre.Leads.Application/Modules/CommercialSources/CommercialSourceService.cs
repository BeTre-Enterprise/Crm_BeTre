using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialSources.Dtos;
using BeTre.Leads.Application.Modules.CommercialSources.Interfaces;
using BeTre.Leads.Domain.CommercialSources;
using FluentValidation;
using FluentValidation.Results;

namespace BeTre.Leads.Application.Modules.CommercialSources;

public sealed class CommercialSourceService : ICommercialSourceService
{
    private readonly ICommercialSourceRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<CommercialSourceCreateRequest> _createValidator;
    private readonly IValidator<CommercialSourceUpdateRequest> _updateValidator;

    public CommercialSourceService(
        ICommercialSourceRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<CommercialSourceCreateRequest> createValidator,
        IValidator<CommercialSourceUpdateRequest> updateValidator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public Task<IReadOnlyCollection<CommercialSourceDto>> ListAsync(bool activeOnly, CancellationToken ct) =>
        _repo.ListAsync(activeOnly, ct);

    public async Task<CommercialSourceDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: false, ct);
        return source is null ? null : Map(source);
    }

    public async Task<CommercialSourceDto> CreateAsync(CommercialSourceCreateRequest request, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(request, ct);

        var code = CommercialSource.Normalize(request.code);

        if (await _repo.CodeExistsAsync(code, exceptId: null, ct))
            throw FieldValidation("code", "Ja existe uma origem com este codigo.");

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: null, ct))
            throw FieldValidation("name", "Ja existe uma origem com este nome.");

        var source = CommercialSource.Create(request.code, request.name, request.description, request.sortOrder);

        await _repo.AddAsync(source, ct);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialSourceCreate, source.Id, null, Map(source), ct);

        return Map(source);
    }

    public async Task<CommercialSourceDto?> UpdateAsync(Guid id, CommercialSourceUpdateRequest request, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(request, ct);

        var source = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (source is null)
            return null;

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: id, ct))
            throw FieldValidation("name", "Ja existe uma origem com este nome.");

        var oldValues = Map(source);
        source.Update(request.name, request.description, request.sortOrder);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialSourceUpdate, id, oldValues, Map(source), ct);

        return Map(source);
    }

    public async Task<CommercialSourceDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (source is null)
            return null;

        var oldValues = Map(source);
        source.Deactivate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialSourceDeactivate, id, oldValues, Map(source), ct);

        return Map(source);
    }

    public async Task<CommercialSourceDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (source is null)
            return null;

        var oldValues = Map(source);
        source.Activate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialSourceActivate, id, oldValues, Map(source), ct);

        return Map(source);
    }

    public async Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (source is null)
            return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete("CommercialSource");
        ReferenceCatalogGuard.EnsureNotFallback(source.Code == CommercialSourceSeed.FallbackCode, "origem comercial");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));
        var trimmed = ReferenceCatalogGuard.RequireReason(reason);

        var deleted = Map(source);
        _repo.Remove(source);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.CommercialSourceDelete, id, deleted, deleted, ct, trimmed);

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
        string? reason = null)
    {
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: "CommercialSource",
            EntityId: id.ToString(),
            OldValuesJson: oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(newValues),
            MetadataJson: reason is null ? null : JsonSerializer.Serialize(new { reason })), ct);
    }

    private static CommercialSourceDto Map(CommercialSource source) => new(
        source.Id,
        source.Code,
        source.Name,
        source.Description,
        source.SortOrder,
        source.IsActive,
        source.CreatedAt,
        source.UpdatedAt);
}
