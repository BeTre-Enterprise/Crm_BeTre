using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Estimates.Dtos;
using BeTre.Leads.Application.Modules.Estimates.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Domain.Shared.Exceptions;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Estimates;

public sealed class EstimateService : IEstimateService
{
    private readonly IEstimateRepository _repo;
    private readonly IEstimateCalculationService _calculation;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly IValidator<EstimateUpsertRequest> _validator;

    public EstimateService(
        IEstimateRepository repo,
        IEstimateCalculationService calculation,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        IValidator<EstimateUpsertRequest> validator)
    {
        _repo = repo;
        _calculation = calculation;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _validator = validator;
    }

    public Task<PagedResult<EstimateDto>> SearchAsync(EstimateListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<EstimateDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDetailsByIdAsync(id, ct);
    }

    public async Task<EstimateDetailsDto> CreateAsync(Guid opportunityId, EstimateUpsertRequest request, CancellationToken ct)
    {
        await ValidateRequestAsync(request, ct);

        if (!await _repo.OpportunityExistsAsync(opportunityId, ct))
            throw new ValidationException("OpportunityId nao encontrado.");

        var version = await _repo.GetNextVersionAsync(opportunityId, ct);
        var estimate = Estimate.Create(
            opportunityId,
            version,
            request.validUntil,
            request.notes,
            request.currency,
            request.markupPercent,
            request.discountAmount,
            request.adjustmentAmount,
            await _calculation.BuildLinesWithRatesAsync(request.lines, request.currency, DateTime.UtcNow, ct),
            BuildAssumptions(request.assumptions),
            BuildOutOfScope(request.outOfScope));

        await _repo.AddAsync(estimate, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(estimate.Id, ct) ?? MapDetails(estimate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateCreate,
            EntityType: "Estimate",
            EntityId: estimate.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordMilestoneAsync(
            estimate,
            TimelineEventTypes.EstimateCreated,
            $"Estimativa v{estimate.Version} criada",
            ct);

        return dto;
    }

    public async Task<EstimateDetailsDto?> UpdateAsync(Guid id, EstimateUpsertRequest request, CancellationToken ct)
    {
        await ValidateRequestAsync(request, ct);

        var estimate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (estimate is null)
            return null;

        if (estimate.Status != EstimateStatus.Draft)
            throw new DomainException("Somente estimates em Draft podem ser alteradas.");

        ConcurrencyGuard.EnsureMatches(request.rowVersion, estimate.RowVersion);

        var newLines = await _calculation.BuildLinesWithRatesAsync(request.lines, request.currency, DateTime.UtcNow, ct);
        var newAssumptions = BuildAssumptions(request.assumptions);
        var newOutOfScope = BuildOutOfScope(request.outOfScope);
        var oldValues = JsonSerializer.Serialize(MapDetails(estimate));

        _repo.RemoveChildren(estimate);
        await _uow.CommitAsync(ct);
        _repo.ClearTracking();

        estimate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (estimate is null)
            return null;

        estimate.UpdateDraft(
            request.validUntil,
            request.notes,
            request.currency,
            request.markupPercent,
            request.discountAmount,
            request.adjustmentAmount,
            newLines,
            newAssumptions,
            newOutOfScope);
        _repo.MarkChildrenAdded(estimate);

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(estimate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateUpdate,
            EntityType: "Estimate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<EstimateDetailsDto?> ApproveAsync(Guid id, EstimateApproveRequest? request, CancellationToken ct)
    {
        var estimate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (estimate is null)
            return null;

        if (request?.rowVersion is { Length: > 0 })
            ConcurrencyGuard.EnsureMatches(request.rowVersion, estimate.RowVersion);

        var oldValues = JsonSerializer.Serialize(MapDetails(estimate));
        estimate.Approve();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(estimate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateApprove,
            EntityType: "Estimate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordMilestoneAsync(
            estimate,
            TimelineEventTypes.EstimateApproved,
            $"Estimativa v{estimate.Version} aprovada",
            ct);

        return dto;
    }

    public async Task<EstimateDetailsDto?> ReorderLinesAsync(Guid id, EstimateReorderLinesRequest request, CancellationToken ct)
    {
        if (request?.lineIds is null || request.lineIds.Count == 0)
            throw new ValidationException("Informe a ordem das linhas.");

        var estimate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (estimate is null)
            return null;

        if (estimate.RowVersion.Length > 0 && (request.rowVersion is null || request.rowVersion.Length == 0))
            throw new ValidationException("Informe a versao da estimativa (rowVersion).");

        if (request.rowVersion is null)
            throw new ValidationException("Informe a versao da estimativa (rowVersion).");

        ConcurrencyGuard.EnsureMatches(request.rowVersion, estimate.RowVersion);

        var oldValues = JsonSerializer.Serialize(MapDetails(estimate));
        estimate.ReorderLines(request.lineIds);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(estimate);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateReorderLines,
            EntityType: "Estimate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<EstimateDetailsDto?> CloneAsync(Guid id, CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: false, ct);
        if (source is null)
            return null;

        var version = await _repo.GetNextVersionAsync(source.OpportunityId, ct);
        var clone = Estimate.CloneDraft(source, version);

        await _repo.AddAsync(clone, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(clone.Id, ct) ?? MapDetails(clone);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateClone,
            EntityType: "Estimate",
            EntityId: clone.Id.ToString(),
            OldValuesJson: JsonSerializer.Serialize(new { SourceEstimateId = id }),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordMilestoneAsync(
            clone,
            TimelineEventTypes.EstimateCloned,
            $"Estimativa v{clone.Version} montada a partir da v{source.Version}",
            ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var estimate = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (estimate is null)
            return false;

        var oldValues = JsonSerializer.Serialize(await _repo.GetDetailsByIdAsync(id, ct));
        estimate.SoftDelete();
        await _uow.CommitAsync(ct);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.EstimateDelete,
            EntityType: "Estimate",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);
        return true;
    }

    private async Task RecordMilestoneAsync(Estimate estimate, string type, string title, CancellationToken ct)
    {
        var (companyId, contactId) = await _repo.GetOpportunityContextAsync(estimate.OpportunityId, ct);

        await _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Estimate,
            estimate.Id,
            type,
            title,
            Summary: $"{estimate.Currency} {estimate.FinalPrice:N2} · {estimate.TotalHours:N2} h",
            CompanyId: companyId,
            ContactId: contactId,
            OpportunityId: estimate.OpportunityId,
            Metadata: new Dictionary<string, string?>
            {
                ["estimateId"] = estimate.Id.ToString(),
                ["version"] = estimate.Version.ToString(),
                ["status"] = estimate.Status.ToString(),
                ["finalPrice"] = estimate.FinalPrice.ToString("0.00"),
                ["currency"] = estimate.Currency
            },
            SourceEventId: $"{type}:{estimate.Id}"), ct);
    }

    private async Task ValidateRequestAsync(EstimateUpsertRequest request, CancellationToken ct)
    {
        await _validator.ValidateAndThrowAsync(request, ct);
        await EnsureLaborRolesAreAvailableAsync(request.lines, ct);
    }

    private async Task EnsureLaborRolesAreAvailableAsync(
        IReadOnlyCollection<EstimateLineRequest>? lines,
        CancellationToken ct)
    {
        if (lines is null || lines.Count == 0)
            return;

        var unavailable = await _repo.GetUnavailableLaborRoleIdsAsync(
            lines.Select(line => line.laborRoleId).ToArray(), ct);

        if (unavailable.Count == 0)
            return;

        throw new ValidationException(
            "Papel de trabalho indisponivel para composicao nova: "
            + string.Join(", ", unavailable)
            + ". Papel inativo continua legivel nas estimativas antigas, mas nao entra em linha nova.");
    }

    private static IReadOnlyCollection<EstimateAssumption> BuildAssumptions(IReadOnlyCollection<string>? assumptions)
    {
        return assumptions?.Select(EstimateAssumption.Create).ToList() ?? (IReadOnlyCollection<EstimateAssumption>)Array.Empty<EstimateAssumption>();
    }

    private static IReadOnlyCollection<EstimateOutOfScope> BuildOutOfScope(IReadOnlyCollection<string>? outOfScope)
    {
        return outOfScope?.Select(EstimateOutOfScope.Create).ToList() ?? (IReadOnlyCollection<EstimateOutOfScope>)Array.Empty<EstimateOutOfScope>();
    }

    private static EstimateDetailsDto MapDetails(Estimate estimate)
    {
        return new EstimateDetailsDto(
            estimate.Id,
            estimate.OpportunityId,
            estimate.Version,
            estimate.Status,
            estimate.ValidUntil,
            estimate.Notes,
            estimate.TotalHours,
            estimate.TotalCost,
            estimate.Currency,
            estimate.MarkupPercent,
            estimate.GrossPrice,
            estimate.DiscountAmount,
            estimate.AdjustmentAmount,
            estimate.FinalPrice,
            estimate.TotalPrice,
            estimate.CreatedAt,
            estimate.UpdatedAt,
            estimate.RowVersion,
            estimate.Lines.OrderBy(x => x.SortOrder).Select(x => new EstimateLineDto(x.Id, x.LaborRoleId, x.LaborRoleName, x.LaborRoleLevel, x.Description, x.Hours, x.HourlyRateSnapshot, x.LineTotal)).ToList(),
            estimate.Assumptions.Select(x => new EstimateAssumptionDto(x.Id, x.Text)).ToList(),
            estimate.OutOfScope.Select(x => new EstimateOutOfScopeDto(x.Id, x.Text)).ToList());
    }
}
