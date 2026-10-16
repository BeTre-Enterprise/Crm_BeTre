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

namespace BeTre.Leads.Application.Modules.Opportunities;

public sealed class OpportunityStageService : IOpportunityStageService
{
    private readonly IOpportunityStageRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IValidator<OpportunityStageRequest> _validator;

    public OpportunityStageService(
        IOpportunityStageRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        IValidator<OpportunityStageRequest> validator)
    {
        _repo = repo;
        _uow = uow;
        _audit = audit;
        _validator = validator;
    }

    public Task<IReadOnlyCollection<OpportunityStageDto>> ListAsync(bool activeOnly, CancellationToken ct)
    {
        return _repo.ListAsync(activeOnly, ct);
    }

    public async Task<OpportunityStageDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var stage = await _repo.GetByIdAsync(id, tracking: false, ct);
        return stage is null ? null : Map(stage);
    }

    public async Task<OpportunityStageDto> CreateAsync(OpportunityStageRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        await EnsureSortOrderAvailableAsync(request.sortOrder, null, ct);
        await EnsureNameAvailableAsync(request.name, null, ct);

        var stage = OpportunityStage.Create(request.name, request.description, request.sortOrder);
        stage.SetAttentionDays(request.attentionDays);
        if (!request.isActive)
            stage.Deactivate();

        await _repo.AddAsync(stage, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageCreate,
            EntityType: "OpportunityStage",
            EntityId: stage.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(Map(stage))), ct);

        return Map(stage);
    }

    public async Task<OpportunityStageDto?> UpdateAsync(Guid id, OpportunityStageRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        await EnsureSortOrderAvailableAsync(request.sortOrder, id, ct);
        await EnsureNameAvailableAsync(request.name, id, ct);

        var stage = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (stage is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(stage));
        stage.Update(request.name, request.description, request.sortOrder, request.isActive, request.attentionDays);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageUpdate,
            EntityType: "OpportunityStage",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(Map(stage))), ct);

        return Map(stage);
    }

    public async Task<OpportunityStageDto?> DeactivateAsync(Guid id, CancellationToken ct)
    {
        var stage = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (stage is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(stage));
        stage.Deactivate();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageDeactivate,
            EntityType: "OpportunityStage",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(Map(stage))), ct);

        return Map(stage);
    }

    public async Task<IReadOnlyCollection<OpportunityStageDto>> ReorderAsync(
        ReorderOpportunityStagesRequest request,
        CancellationToken ct)
    {
        var orderedIds = request.stageIds?.ToList() ?? [];
        if (orderedIds.Count == 0 || orderedIds.Count != orderedIds.Distinct().Count())
            throw new ValidationException("Informe todas as etapas uma única vez para reordenar.");

        var oldValues = await _repo.ListAsync(activeOnly: false, ct);
        var reordered = await _uow.ExecuteInTransactionAsync(async token =>
        {
            var stages = (await _repo.ListEntitiesAsync(tracking: true, token)).ToList();
            if (stages.Count != orderedIds.Count || stages.Any(stage => !orderedIds.Contains(stage.Id)))
                throw new ValidationException("A lista de etapas está desatualizada. Recarregue e tente novamente.");

            var byId = stages.ToDictionary(stage => stage.Id);
            for (var index = 0; index < orderedIds.Count; index++)
                byId[orderedIds[index]].SetTemporarySortOrder(-(index + 1));

            await _uow.CommitAsync(token);

            for (var index = 0; index < orderedIds.Count; index++)
                byId[orderedIds[index]].ChangeSortOrder(index + 1);

            await _uow.CommitAsync(token);
            return orderedIds.Select(id => Map(byId[id])).ToList();
        }, ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageReorder,
            EntityType: "OpportunityStageCollection",
            EntityId: null,
            OldValuesJson: JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(reordered)), ct);

        return reordered;
    }

    public async Task<OpportunityStageDto?> ActivateAsync(Guid id, CancellationToken ct)
    {
        var stage = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (stage is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(stage));
        stage.Activate();
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageActivate,
            EntityType: "OpportunityStage",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(Map(stage))), ct);

        return Map(stage);
    }

    public async Task<bool> DeleteAsync(Guid id, string? reason, CancellationToken ct)
    {
        var stage = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (stage is null)
            return false;

        ReferenceCatalogGuard.EnsurePolicyAllowsDelete("OpportunityStage");
        ReferenceCatalogGuard.EnsureUnused(await _repo.CountUsagesAsync(id, ct));

        var trimmed = ReferenceCatalogGuard.RequireReason(reason);

        var deleted = JsonSerializer.Serialize(Map(stage));
        _repo.Remove(stage);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityStageDelete,
            EntityType: "OpportunityStage",
            EntityId: id.ToString(),
            OldValuesJson: deleted,
            NewValuesJson: deleted,
            MetadataJson: JsonSerializer.Serialize(new { reason = trimmed })), ct);

        return true;
    }

    private static OpportunityStageDto Map(OpportunityStage stage)
    {
        return new OpportunityStageDto(
            stage.Id,
            stage.Name,
            stage.Description,
            stage.SortOrder,
            stage.IsActive,
            stage.CreatedAt,
            stage.UpdatedAt,
            stage.AttentionDays);
    }

    private async Task EnsureSortOrderAvailableAsync(int sortOrder, Guid? excludingId, CancellationToken ct)
    {
        if (await _repo.SortOrderExistsAsync(sortOrder, excludingId, ct))
            throw new ValidationException("Já existe uma etapa nesta ordem. Reordene as etapas pela lista.");
    }

    private async Task EnsureNameAvailableAsync(string name, Guid? excludingId, CancellationToken ct)
    {
        if (await _repo.NameExistsAsync(name.Trim(), excludingId, ct))
            throw new ValidationException("Já existe uma etapa com este nome.");
    }
}
