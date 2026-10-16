using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.Modules.Opportunities.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Opportunities;

public sealed class OpportunityService : IOpportunityService
{
    private readonly IOpportunityRepository _repo;
    private readonly IOpportunityStageRepository _stageRepo;
    private readonly IOpportunityCategoryRepository _categoryRepo;
    private readonly ICommercialReasonRepository<OpportunityLossReason> _lossReasons;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly ITimelineWriter _timeline;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IValidator<OpportunityUpsertRequest> _upsertValidator;
    private readonly IValidator<MoveOpportunityStageRequest> _moveValidator;
    private readonly IValidator<MarkOpportunityWonRequest> _wonValidator;
    private readonly IValidator<MarkOpportunityLostRequest> _lostValidator;

    public OpportunityService(
        IOpportunityRepository repo,
        IOpportunityStageRepository stageRepo,
        IOpportunityCategoryRepository categoryRepo,
        ICommercialReasonRepository<OpportunityLossReason> lossReasons,
        IUnitOfWork uow,
        IAuditWriter audit,
        ITimelineWriter timeline,
        INotificationDispatcher dispatcher,
        IValidator<OpportunityUpsertRequest> upsertValidator,
        IValidator<MoveOpportunityStageRequest> moveValidator,
        IValidator<MarkOpportunityWonRequest> wonValidator,
        IValidator<MarkOpportunityLostRequest> lostValidator)
    {
        _repo = repo;
        _stageRepo = stageRepo;
        _categoryRepo = categoryRepo;
        _lossReasons = lossReasons;
        _uow = uow;
        _audit = audit;
        _timeline = timeline;
        _dispatcher = dispatcher;
        _upsertValidator = upsertValidator;
        _moveValidator = moveValidator;
        _wonValidator = wonValidator;
        _lostValidator = lostValidator;
    }

    public Task<PagedResult<OpportunityDto>> SearchAsync(OpportunityListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<OpportunityBoardDto> GetBoardAsync(
        OpportunityBoardRequest request,
        OwnershipScope scope,
        Guid userId,
        CancellationToken ct)
    {
        return _repo.GetBoardAsync(request, scope, userId, ct);
    }

    public async Task<IReadOnlyCollection<OpportunityStageHistoryDto>?> GetStageHistoryAsync(Guid id, CancellationToken ct)
    {
        if (await _repo.GetByIdAsync(id, tracking: false, ct) is null)
            return null;

        return await _repo.GetStageHistoryAsync(id, ct);
    }

    public Task<OpportunityDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _repo.GetDtoByIdAsync(id, ct);
    }

    public async Task<OpportunityDto> CreateAsync(OpportunityUpsertRequest request, CancellationToken ct)
    {
        await ValidateUpsertAsync(request, ct);

        var opportunity = Opportunity.Create(
            request.title,
            request.companyId,
            request.primaryContactId,
            request.ownerUserId,
            request.categoryId,
            request.stageId,
            request.expectedValue,
            request.revenueRecurrence,
            request.probability,
            request.expectedCloseDate);

        await _repo.AddAsync(opportunity, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(opportunity.Id, ct) ?? Map(opportunity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityCreate,
            EntityType: "Opportunity",
            EntityId: opportunity.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordAsync(opportunity, TimelineEventTypes.OpportunityCreated, "Oportunidade criada",
            opportunity.Title, "created", ct);

        return dto;
    }

    public async Task<OpportunityDto?> UpdateAsync(Guid id, OpportunityUpsertRequest request, CancellationToken ct)
    {
        await ValidateUpsertAsync(request, ct);

        var opportunity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (opportunity is null)
            return null;

        ConcurrencyGuard.EnsureMatches(request.rowVersion, opportunity.RowVersion);

        var oldValues = JsonSerializer.Serialize(Map(opportunity));
        var previousOwner = opportunity.OwnerUserId;

        if (request.stageId != opportunity.StageId)
            throw new DomainException("Para mudar a etapa use o endpoint de move-stage.");

        opportunity.Update(
            request.title,
            request.companyId,
            request.primaryContactId,
            request.ownerUserId,
            request.categoryId,
            opportunity.StageId,
            request.expectedValue,
            request.revenueRecurrence,
            request.probability,
            request.expectedCloseDate);
        if (previousOwner != opportunity.OwnerUserId && opportunity.OwnerUserId is { } newOwner)
        {
            await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
                newOwner,
                NotificationCatalog.OpportunityAssigned,
                "Negocio atribuido a voce",
                $"O negocio \"{opportunity.Title}\" agora e sua responsabilidade.",
                opportunity.Id,
                Discriminator: newOwner.ToString(),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    opportunityId = opportunity.Id,
                    previousOwnerUserId = previousOwner
                })), ct);
        }

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(opportunity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityUpdate,
            EntityType: "Opportunity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        return dto;
    }

    public async Task<OpportunityDto?> MoveStageAsync(Guid id, MoveOpportunityStageRequest request, Guid? changedByUserId, CancellationToken ct)
    {
        await _moveValidator.ValidateAndThrowAsync(request, ct);

        var targetStage = await _stageRepo.GetByIdAsync(request.stageId, tracking: false, ct);
        if (targetStage is null || !targetStage.IsActive)
            throw new ValidationException("StageId não encontrado ou inativo.");

        return await _uow.ExecuteInTransactionAsync<OpportunityDto?>(async token =>
        {
            var opportunity = await _repo.GetByIdAsync(id, tracking: true, token);
            if (opportunity is null)
                return null;

            var fromStageId = opportunity.StageId;
            var oldValues = JsonSerializer.Serialize(new { StageId = fromStageId, opportunity.Status });

            opportunity.MoveStage(request.stageId);

            var history = OpportunityStageHistory.Create(
                opportunity.Id,
                fromStageId,
                request.stageId,
                request.reason,
                changedByUserId);

            await _repo.AddStageHistoryAsync(history, token);
            await _uow.CommitAsync(token);

            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.OpportunityMoveStage,
                EntityType: "Opportunity",
                EntityId: id.ToString(),
                OldValuesJson: oldValues,
                NewValuesJson: JsonSerializer.Serialize(new { opportunity.StageId, opportunity.Status }),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    OpportunityId = id,
                    FromStageId = fromStageId,
                    ToStageId = request.stageId,
                    Reason = history.Reason,
                    ChangedByUserId = changedByUserId,
                    StageHistoryId = history.Id
                })), token);

            await RecordAsync(
                opportunity,
                TimelineEventTypes.OpportunityStageChanged,
                "Oportunidade mudou de etapa",
                history.Reason,
                $"stage:{history.Id}",
                token);

            return await _repo.GetDtoByIdAsync(id, token) ?? Map(opportunity);
        }, ct);
    }

    public async Task<OpportunityDto?> MarkWonAsync(Guid id, MarkOpportunityWonRequest request, CancellationToken ct)
    {
        await _wonValidator.ValidateAndThrowAsync(request, ct);

        var opportunity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (opportunity is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(opportunity));
        opportunity.MarkWon(request.wonValue);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(opportunity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityMarkWon,
            EntityType: "Opportunity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordAsync(opportunity, TimelineEventTypes.OpportunityWon, "Oportunidade ganha",
            opportunity.Title, "won", ct);

        return dto;
    }

    public async Task<OpportunityDto?> MarkLostAsync(Guid id, MarkOpportunityLostRequest request, CancellationToken ct)
    {
        await _lostValidator.ValidateAndThrowAsync(request, ct);

        var opportunity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (opportunity is null)
            return null;

        await EnsureLossReasonIsUsableAsync(request.lossReasonId, ct);

        var oldValues = JsonSerializer.Serialize(Map(opportunity));
        opportunity.MarkLost(request.lossReasonId, request.reason);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(opportunity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityMarkLost,
            EntityType: "Opportunity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordAsync(opportunity, TimelineEventTypes.OpportunityLost, "Oportunidade perdida",
            opportunity.Title, "lost", ct);

        return dto;
    }

    public async Task<OpportunityDto?> ReopenAsync(Guid id, CancellationToken ct)
    {
        var opportunity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (opportunity is null)
            return null;

        var oldValues = JsonSerializer.Serialize(Map(opportunity));
        opportunity.Reopen();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDtoByIdAsync(id, ct) ?? Map(opportunity);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityReopen,
            EntityType: "Opportunity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            NewValuesJson: JsonSerializer.Serialize(dto)), ct);

        await RecordAsync(opportunity, TimelineEventTypes.OpportunityReopened, "Oportunidade reaberta",
            opportunity.Title, $"reopened:{DateTime.UtcNow:O}", ct);

        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var opportunity = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (opportunity is null)
            return false;

        var oldValues = JsonSerializer.Serialize(Map(opportunity));
        opportunity.SoftDelete();
        await _uow.CommitAsync(ct);
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.OpportunityDelete,
            EntityType: "Opportunity",
            EntityId: id.ToString(),
            OldValuesJson: oldValues), ct);
        return true;
    }

    private async Task EnsureLossReasonIsUsableAsync(Guid lossReasonId, CancellationToken ct)
    {
        if (!await _lossReasons.ActiveExistsAsync(lossReasonId, ct))
            throw new ValidationException("Motivo de perda nao encontrado ou inativo.");
    }

    private async Task ValidateUpsertAsync(OpportunityUpsertRequest request, CancellationToken ct)
    {
        await _upsertValidator.ValidateAndThrowAsync(request, ct);

        if (!await _repo.CompanyExistsAsync(request.companyId, ct))
            throw new ValidationException("CompanyId não encontrado.");

        if (!await _stageRepo.ActiveExistsAsync(request.stageId, ct))
            throw new ValidationException("StageId não encontrado ou inativo.");

        if (request.primaryContactId is Guid contactId &&
            !await _repo.ContactBelongsToCompanyAsync(contactId, request.companyId, ct))
        {
            throw new ValidationException("PrimaryContactId não encontrado para esta empresa.");
        }

        if (request.ownerUserId is Guid ownerUserId && !await _repo.UserExistsAsync(ownerUserId, ct))
            throw new ValidationException("OwnerUserId não encontrado.");

        if (request.categoryId is Guid categoryId && !await _categoryRepo.ActiveExistsAsync(categoryId, ct))
            throw new ValidationException("Categoria da oportunidade não encontrada ou inativa.");
    }

    private static OpportunityDto Map(Opportunity opportunity)
    {
        return new OpportunityDto(
            opportunity.Id,
            opportunity.Title,
            opportunity.CompanyId,
            CompanyName: null,
            opportunity.PrimaryContactId,
            PrimaryContactName: null,
            StakeholderCount: null,
            DaysInStage: null,
            IsStalled: null,
            HasNoNextStep: null,
            opportunity.OwnerUserId,
            opportunity.CategoryId,
            CategoryName: null,
            opportunity.StageId,
            StageName: null,
            opportunity.Status,
            opportunity.ExpectedValue,
            opportunity.RevenueRecurrence,
            opportunity.Probability,
            opportunity.ExpectedCloseDate,
            opportunity.WonAt,
            opportunity.LostAt,
            opportunity.LostReason,
            opportunity.LossReasonId,
            opportunity.SourceId,
            opportunity.ConvertedFromLeadId,
            opportunity.CreatedAt,
            opportunity.UpdatedAt,
            opportunity.RowVersion);
    }

    private Task RecordAsync(
        Opportunity opportunity,
        string type,
        string title,
        string? summary,
        string stage,
        CancellationToken ct)
    {
        return _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Opportunity,
            opportunity.Id,
            type,
            title,
            Summary: summary,
            CompanyId: opportunity.CompanyId,
            ContactId: opportunity.PrimaryContactId,
            OpportunityId: opportunity.Id,
            LeadId: opportunity.ConvertedFromLeadId,
            Metadata: new Dictionary<string, string?>
            {
                ["opportunityId"] = opportunity.Id.ToString(),
                ["status"] = opportunity.Status.ToString(),
                ["stageId"] = opportunity.StageId.ToString()
            },
            SourceEventId: $"opportunity-{stage}:{opportunity.Id}"), ct);
    }

}
