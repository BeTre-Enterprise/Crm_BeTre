using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.ReferenceCatalogs;
using BeTre.Leads.Domain.Opportunities;
using FluentValidation;
using FluentValidation.Results;

namespace BeTre.Leads.Application.Modules.Opportunities;

public sealed class OpportunityCategoryService : IOpportunityCategoryService
{
    private readonly IOpportunityCategoryRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<OpportunityCategoryRequest> _validator;

    public OpportunityCategoryService(IOpportunityCategoryRepository repo, IUnitOfWork uow, IAuditWriter audit, IValidator<OpportunityCategoryRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<IReadOnlyCollection<OpportunityCategoryDto>> ListAsync(bool activeOnly, CancellationToken ct) => _repo.ListAsync(activeOnly, ct);

    public async Task<OpportunityCategoryDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var category = await _repo.GetByIdAsync(id, false, ct);
        return category is null ? null : Map(category);
    }

    public async Task<OpportunityCategoryDto> CreateAsync(OpportunityCategoryRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: null, ct))
            throw FieldValidation("name", "Ja existe uma categoria com este nome.");

        var category = OpportunityCategory.Create(request.name, request.description);
        if (!request.isActive) category.Deactivate();
        await _repo.AddAsync(category, ct);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.OpportunityCategoryCreate, category.Id, null, Map(category), ct);
        return Map(category);
    }

    public async Task<OpportunityCategoryDto?> UpdateAsync(Guid id, OpportunityCategoryRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        var category = await _repo.GetByIdAsync(id, true, ct);
        if (category is null) return null;

        if (await _repo.NameExistsAsync(request.name.Trim(), exceptId: id, ct))
            throw FieldValidation("name", "Ja existe uma categoria com este nome.");

        var old = Map(category);
        category.Update(request.name, request.description, request.isActive);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.OpportunityCategoryUpdate, id, old, Map(category), ct);
        return Map(category);
    }

    public async Task<OpportunityCategoryDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var category = await _repo.GetByIdAsync(id, true, ct);
        if (category is null) return null;
        var old = Map(category);
        category.Deactivate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.OpportunityCategoryDeactivate, id, old, Map(category), ct);
        return Map(category);
    }

    public async Task<OpportunityCategoryDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var category = await _repo.GetByIdAsync(id, true, ct);
        if (category is null) return null;
        var old = Map(category);
        category.Activate();
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.OpportunityCategoryActivate, id, old, Map(category), ct);
        return Map(category);
    }

    public async Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var category = await _repo.GetByIdAsync(id, true, ct);
        if (category is null) return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete("OpportunityCategory");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));
        var trimmed = ReferenceCatalogGuard.RequireReason(reason);

        var deleted = Map(category);
        _repo.Remove(category);
        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.OpportunityCategoryDelete, id, deleted, deleted, ct, trimmed);

        return true;
    }

    private static ValidationException FieldValidation(string propertyName, string message) =>
        new(new[] { new ValidationFailure(propertyName, message) });

    private Task WriteAuditAsync(
        string action,
        Guid id,
        object? oldValue,
        object newValue,
        CancellationToken ct,
        string? reason = null) =>
        _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: "OpportunityCategory",
            EntityId: id.ToString(),
            OldValuesJson: oldValue is null ? null : JsonSerializer.Serialize(oldValue),
            NewValuesJson: JsonSerializer.Serialize(newValue),
            MetadataJson: reason is null ? null : JsonSerializer.Serialize(new { reason })), ct);

    private static OpportunityCategoryDto Map(OpportunityCategory category) =>
        new(category.Id, category.Name, category.Description, category.IsActive, category.CreatedAt, category.UpdatedAt);
}
