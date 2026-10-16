using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Concurrency;
using BeTre.Leads.Application.Common.Errors;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Application.Modules.CommercialRecords;
using BeTre.Leads.Application.Modules.CommercialRecords.Interfaces;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Application.Modules.CommercialReasons.Interfaces;
using BeTre.Leads.Domain.CommercialReasons;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.CommercialRecords;
using BeTre.Leads.Domain.Notifications;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BeTre.Leads.Application.Modules.Proposals;

public sealed class ProposalService : IProposalService
{
    private readonly IProposalRepository _repo;
    private readonly ICommercialReasonRepository<OpportunityLossReason> _lossReasons;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IValidator<ProposalUpsertRequest> _upsertValidator;
    private readonly IValidator<ProposalRejectRequest> _rejectValidator;
    private readonly IProposalBrandingAssets _brandingAssets;
    private readonly IProposalDocumentRenderer _documentRenderer;
    private readonly IEmailSender _email;
    private readonly ICommercialRecordRepository _commercialRecords;
    private readonly IAttachmentFileStorage _attachmentStorage;
    private readonly ITimelineRepository _timeline;
    private readonly ITimelineWriter _timelineWriter;
    private readonly ICommercialAgreementFactory _agreements;

    public ProposalService(
        IProposalRepository repo,
        IUnitOfWork uow,
        IAuditWriter audit,
        INotificationDispatcher dispatcher,
        IValidator<ProposalUpsertRequest> upsertValidator,
        IValidator<ProposalRejectRequest> rejectValidator,
        IProposalBrandingAssets brandingAssets,
        IProposalDocumentRenderer documentRenderer,
        IEmailSender email,
        ICommercialRecordRepository commercialRecords,
        IAttachmentFileStorage attachmentStorage,
        ITimelineRepository timeline,
        ITimelineWriter timelineWriter,
        ICommercialAgreementFactory agreements,
        ICommercialReasonRepository<OpportunityLossReason> lossReasons)
    {
        _repo = repo;
        _lossReasons = lossReasons;
        _uow = uow;
        _audit = audit;
        _dispatcher = dispatcher;
        _upsertValidator = upsertValidator;
        _rejectValidator = rejectValidator;
        _brandingAssets = brandingAssets;
        _documentRenderer = documentRenderer;
        _email = email;
        _commercialRecords = commercialRecords;
        _attachmentStorage = attachmentStorage;
        _timeline = timeline;
        _timelineWriter = timelineWriter;
        _agreements = agreements;
    }

    public Task<PagedResult<ProposalDto>> SearchAsync(ProposalListRequest request, CancellationToken ct)
    {
        return _repo.SearchAsync(request, ct);
    }

    public Task<ProposalDetailsDto?> GetByIdAsync(Guid id, CancellationToken ct, bool includeRemoved = false)
    {
        return _repo.GetDetailsByIdAsync(id, ct, includeRemoved);
    }

    public async Task<string?> GenerateHtmlAsync(Guid id, CancellationToken ct)
    {
        var proposal = await _repo.GetDetailsByIdAsync(id, ct);
        if (proposal is null)
            return null;

        return _documentRenderer.RenderHtml(await BuildSnapshotAsync(proposal, ct));
    }

    public async Task<ProposalPdfDocumentDto?> GeneratePdfAsync(Guid id, Guid actorUserId, CancellationToken ct)
    {
        if (actorUserId == Guid.Empty || !await _commercialRecords.UserExistsAsync(actorUserId, ct))
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");

        var proposal = await _repo.GetDetailsByIdAsync(id, ct);
        if (proposal is null)
            return null;

        var (pdf, fileName, currency, culture) = await BuildPdfPayloadAsync(proposal, "download", ct);
        var archive = await ArchiveProposalPdfAsync(
            proposal,
            actorUserId,
            pdf,
            fileName,
            source: "Download",
            title: "Proposta exportada em PDF",
            channel: null,
            ct);

        await _uow.CommitAsync(ct);
        await WriteAuditAsync(AuditActions.ProposalPdfArchive, id, null, proposal,
            new
            {
                Source = "Download",
                archive.ProposalAttachmentId,
                archive.OpportunityAttachmentId,
                Currency = currency,
                Culture = culture.Name
            }, ct);

        return new ProposalPdfDocumentDto(
            pdf,
            fileName,
            "application/pdf",
            archive.ProposalAttachmentId,
            archive.OpportunityAttachmentId);
    }

    public async Task<ProposalDetailsDto> CreateAsync(Guid opportunityId, ProposalUpsertRequest request, CancellationToken ct)
    {
        await ValidateUpsertAsync(request, ct);
        await ValidateReferencesAsync(opportunityId, request, ct);
        await EnsureNoOpenDraftAsync(opportunityId, ct);

        var version = await _repo.GetNextVersionAsync(opportunityId, ct);
        var proposal = Proposal.Create(
            opportunityId,
            version,
            request.validUntil,
            request.notes,
            request.currency,
            request.markupPercent,
            request.discountAmount,
            request.discountDescription,
            request.adjustmentAmount,
            request.adjustmentDescription,
            request.showItemUnitPrices,
            request.showItemTotals,
            request.showMarkup,
            request.showInternalCosts,
            BuildItems(request.items),
            BuildSections(request.sections));

        await _repo.AddAsync(proposal, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(proposal.Id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(AuditActions.ProposalCreate, proposal.Id, null, dto, ct);

        await RecordProposalMilestoneAsync(
            proposal,
            TimelineEventTypes.ProposalCreated,
            $"Proposta v{proposal.Version} criada",
            MilestoneMoney(proposal),
            ct);

        return dto;
    }

    public async Task<ProposalDetailsDto?> CreateFromEstimateAsync(ProposalFromEstimateRequest request, CancellationToken ct)
    {
        var estimate = await _repo.GetEstimateByIdAsync(request.estimateId, ct);
        if (estimate is null)
            return null;

        await EnsureNoOpenDraftAsync(estimate.OpportunityId, ct);

        var version = await _repo.GetNextVersionAsync(estimate.OpportunityId, ct);
        var proposal = Proposal.Create(
            estimate.OpportunityId,
            version,
            null,
            estimate.Notes,
            estimate.Currency,
            estimate.MarkupPercent,
            estimate.DiscountAmount,
            null,
            estimate.AdjustmentAmount,
            null,
            true,
            true,
            false,
            false,

            estimate.Lines.OrderBy(x => x.SortOrder).Select(x => ProposalItem.Create(
                serviceCatalogItemId: null,
                title: FirstFilled(x.Description, x.LaborRoleName) ?? "Linha da estimativa",
                description: x.Description,
                quantity: x.Hours,
                unitPrice: x.HourlyRateSnapshot,

                serviceCatalogName: x.LaborRoleName)),
            sections: null);

        await _repo.AddAsync(proposal, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(proposal.Id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(
            AuditActions.ProposalCreateFromEstimate,
            proposal.Id,
            new { request.estimateId },
            dto,
            ct);

        await RecordProposalMilestoneAsync(
            proposal,
            TimelineEventTypes.ProposalCreatedFromEstimate,
            $"Proposta v{proposal.Version} criada a partir da estimativa",
            MilestoneMoney(proposal),
            ct);

        return dto;
    }

    private static string? FirstFilled(params string?[] candidates) =>
        candidates.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();

    public async Task<ProposalDetailsDto?> UpdateAsync(Guid id, ProposalUpsertRequest request, CancellationToken ct)
    {
        await ValidateUpsertAsync(request, ct);

        var proposal = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        if (proposal.Status != ProposalStatus.Draft)
            throw new DomainException("Somente propostas em rascunho podem ser alteradas.");

        ConcurrencyGuard.EnsureMatches(request.rowVersion, proposal.RowVersion);

        await ValidateReferencesAsync(proposal.OpportunityId, request, ct);

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));
        var newItems = BuildItems(request.items);
        var newSections = BuildSections(request.sections);

        _repo.RemoveChildren(proposal);
        await _uow.CommitAsync(ct);
        _repo.ClearTracking();

        proposal = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        proposal.UpdateDraft(
            request.validUntil,
            request.notes,
            request.currency,
            request.markupPercent,
            request.discountAmount,
            request.discountDescription,
            request.adjustmentAmount,
            request.adjustmentDescription,
            request.showItemUnitPrices,
            request.showItemTotals,
            request.showMarkup,
            request.showInternalCosts,
            newItems,
            newSections);

        _repo.MarkChildrenAdded(proposal);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(AuditActions.ProposalUpdate, id, oldValues, dto, ct);
        return dto;
    }

    public async Task<ProposalDetailsDto?> SendAsync(Guid id, ProposalSendRequest request, Guid? actorUserId, CancellationToken ct)
    {
        var proposal = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));
        var beforeSend = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(proposal);

        if (request.sendEmail)
        {
            var recipients = (request.recipients ?? Array.Empty<string>())
                .Select(email => email.Trim().ToLowerInvariant())
                .Where(email => !string.IsNullOrWhiteSpace(email))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (recipients.Length == 0)
                throw new ValidationException("Informe ao menos um destinatário para enviar a proposta.");
            if (recipients.Any(email => !IsValidEmail(email)))
                throw new ValidationException("Um ou mais destinatários possuem e-mail inválido.");

            var snapshot = await BuildSnapshotAsync(beforeSend, ct);
            var html = _documentRenderer.RenderEmailBody(snapshot);
            var pdf = _documentRenderer.RenderPdf(snapshot);
            var fileName = _documentRenderer.FileName(beforeSend.Version, "email", snapshot.GeneratedAt);
            await _email.SendProposalAsync(
                recipients,
                $"Proposta comercial v{proposal.Version} - BeTre",
                html,
                pdf,
                fileName,
                ct);

            if (actorUserId is Guid validActorUserId && await _commercialRecords.UserExistsAsync(validActorUserId, ct))
            {
                await ArchiveProposalPdfAsync(
                    beforeSend,
                    validActorUserId,
                    pdf,
                    fileName,
                    source: "Email",
                    title: "Proposta enviada por e-mail",
                    channel: "Email",
                    ct);
            }
        }

        proposal.Send();

        await AddProposalNotificationAsync(
            proposal,
            "ProposalSent",
            "Proposta enviada",
            $"Proposta v{proposal.Version} enviada e aguardando retorno.",
            ct);

        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(AuditActions.ProposalSend, id, oldValues, dto,
            new { request.sendEmail, recipientCount = request.recipients?.Count ?? 0 }, ct);

        await RecordProposalMilestoneAsync(
            proposal,
            TimelineEventTypes.ProposalSent,
            $"Proposta v{proposal.Version} enviada",
            proposal.ValidUntil is { } validUntil
                ? $"{MilestoneMoney(proposal)} · valida ate {validUntil:dd/MM/yyyy}"
                : $"{MilestoneMoney(proposal)} · sem data de validade",
            ct);

        return dto;
    }

    public async Task<ProposalDetailsDto?> CreateRevisionAsync(
        Guid id,
        ProposalRevisionRequest request,
        CancellationToken ct)
    {
        var source = await _repo.GetByIdAsync(id, tracking: false, ct);
        if (source is null)
            return null;

        await EnsureNegotiationIsOpenAsync(source, ct);

        var version = await _repo.GetNextVersionAsync(source.OpportunityId, ct);

        var revision = Proposal.CreateRevision(source, version, request?.reason ?? string.Empty);

        await EnsureNoOpenDraftAsync(source.OpportunityId, ct);

        await _repo.AddAsync(revision, ct);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(revision.Id, ct) ?? MapDetails(revision);
        await WriteAuditAsync(
            AuditActions.ProposalRevision,
            revision.Id,
            null,
            dto,
            new { sourceProposalId = id, sourceVersion = source.Version, reason = request?.reason },
            ct);

        await RecordProposalMilestoneAsync(
            revision,
            TimelineEventTypes.ProposalCreated,
            $"Proposta v{revision.Version} aberta a partir da v{source.Version}",
            string.IsNullOrWhiteSpace(revision.RevisionReason)
                ? MilestoneMoney(revision)
                : $"{MilestoneMoney(revision)} · {revision.RevisionReason}",
            ct);

        return dto;
    }

    public Task<IReadOnlyList<ProposalVersionSummaryDto>> GetVersionsAsync(
        Guid opportunityId,
        CancellationToken ct)
    {
        return _repo.GetVersionSummariesAsync(opportunityId, ct);
    }

    public async Task<ProposalDetailsDto?> AcceptAsync(Guid id, CancellationToken ct)
    {
        return await _uow.ExecuteInTransactionAsync<ProposalDetailsDto?>(async token =>
        {
            var proposal = await _repo.GetByIdAsync(id, tracking: true, token);
            if (proposal is null)
                return null;

            var opportunity = await _repo.GetOpportunityByIdAsync(proposal.OpportunityId, tracking: true, token);
            if (opportunity is null)
                throw new ValidationException("OpportunityId não encontrado.");

            var oldProposalValues = JsonSerializer.Serialize(MapDetails(proposal));
            var oldOpportunityValues = JsonSerializer.Serialize(new
            {
                opportunity.Id,
                opportunity.Status,
                opportunity.ExpectedValue,
                opportunity.WonAt,
                opportunity.LostAt,
                opportunity.LostReason
            });

            await EnsureNegotiationIsOpenAsync(proposal, token);

            proposal.Accept(DateTime.UtcNow);
            opportunity.MarkWon(proposal.Total);

            var agreementId = await _agreements.EnsureForAcceptedProposalAsync(
                proposal,
                CommercialAgreementAcceptanceMethod.RecordedInternally,
                acceptanceContext: null,
                token);

            await AddProposalNotificationAsync(
                proposal,
                "ProposalAccepted",
                "Proposta aceita",
                $"Proposta v{proposal.Version} aceita; oportunidade marcada como ganha.",
                token);

            await _uow.CommitAsync(token);

            var dto = await _repo.GetDetailsByIdAsync(id, token) ?? MapDetails(proposal);

            await WriteAuditAsync(
                AuditActions.ProposalAccept,
                id,
                oldProposalValues,
                dto,
                new
                {
                    ProposalId = proposal.Id,
                    OpportunityId = opportunity.Id,
                    OpportunityStatus = opportunity.Status,
                    ProposalTotal = proposal.Total
                },
                token);

            await _audit.WriteAsync(new AuditWriteRequest(
                Action: AuditActions.OpportunityMarkWon,
                EntityType: "Opportunity",
                EntityId: opportunity.Id.ToString(),
                OldValuesJson: oldOpportunityValues,
                NewValuesJson: JsonSerializer.Serialize(new
                {
                    opportunity.Id,
                    opportunity.Status,
                    opportunity.ExpectedValue,
                    opportunity.WonAt,
                    opportunity.LostAt,
                    opportunity.LostReason
                }),
                MetadataJson: JsonSerializer.Serialize(new
                {
                    ProposalId = proposal.Id,
                    Source = "ProposalAccept"
                })), token);

            await RecordProposalMilestoneAsync(
                proposal,
                TimelineEventTypes.ProposalAccepted,
                $"Proposta v{proposal.Version} aceita",
                $"{MilestoneMoney(proposal)} · negocio marcado como ganho",
                token);

            if (agreementId is { } createdAgreementId)
            {
                await _audit.WriteAsync(new AuditWriteRequest(
                    Action: AuditActions.CommercialAgreementCreate,
                    EntityType: "CommercialAgreement",
                    EntityId: createdAgreementId.ToString(),
                    NewValuesJson: JsonSerializer.Serialize(new
                    {
                        AgreementId = createdAgreementId,
                        ProposalId = proposal.Id,
                        proposal.Version,
                        proposal.OpportunityId,
                        proposal.FinalPrice,
                        proposal.Currency
                    }),
                    MetadataJson: JsonSerializer.Serialize(new { Source = "ProposalAccept" })), token);
            }

            return dto;
        }, ct);
    }

    public async Task<ProposalDetailsDto?> RejectAsync(Guid id, ProposalRejectRequest request, CancellationToken ct)
    {
        await _rejectValidator.ValidateAndThrowAsync(request, ct);

        return await _uow.ExecuteInTransactionAsync<ProposalDetailsDto?>(async token =>
        {
            var proposal = await _repo.GetByIdAsync(id, tracking: true, token);
            if (proposal is null)
                return null;

            var oldProposalValues = JsonSerializer.Serialize(MapDetails(proposal));
            await EnsureNegotiationIsOpenAsync(proposal, token);

            proposal.Reject(request.reason, DateTime.UtcNow);

            string? oldOpportunityValues = null;
            object? newOpportunityValues = null;
            Guid? lostOpportunityId = null;

            if (request.markOpportunityAsLost)
            {
                var opportunity = await _repo.GetOpportunityByIdAsync(proposal.OpportunityId, tracking: true, token);
                if (opportunity is null)
                    throw new ValidationException("OpportunityId não encontrado.");

                oldOpportunityValues = JsonSerializer.Serialize(new
                {
                    opportunity.Id,
                    opportunity.Status,
                    opportunity.WonAt,
                    opportunity.LostAt,
                    opportunity.LostReason
                });

                var lossReasonId = request.lossReasonId
                    ?? await _lossReasons.GetIdByCodeAsync(CommercialReasonSeeds.ProposalRejectedCode, token)
                    ?? throw new ValidationException(
                        "Motivo de perda 'Proposta recusada' nao esta cadastrado. Informe lossReasonId.");

                if (!await _lossReasons.ActiveExistsAsync(lossReasonId, token))
                    throw new ValidationException("Motivo de perda nao encontrado ou inativo.");

                opportunity.MarkLost(lossReasonId, request.reason);
                lostOpportunityId = opportunity.Id;

                newOpportunityValues = new
                {
                    opportunity.Id,
                    opportunity.Status,
                    opportunity.WonAt,
                    opportunity.LostAt,
                    opportunity.LostReason
                };
            }

            await AddProposalNotificationAsync(
                proposal,
                "ProposalRejected",
                "Proposta rejeitada",
                request.markOpportunityAsLost
                    ? $"Proposta v{proposal.Version} rejeitada; oportunidade marcada como perdida."
                    : $"Proposta v{proposal.Version} rejeitada; oportunidade segue aberta.",
                token);

            await _uow.CommitAsync(token);

            var dto = await _repo.GetDetailsByIdAsync(id, token) ?? MapDetails(proposal);

            await WriteAuditAsync(
                AuditActions.ProposalReject,
                id,
                oldProposalValues,
                dto,
                new
                {
                    ProposalId = proposal.Id,
                    proposal.OpportunityId,
                    Reason = proposal.RejectedReason,
                    request.markOpportunityAsLost
                },
                token);

            if (lostOpportunityId is not null)
            {
                await _audit.WriteAsync(new AuditWriteRequest(
                    Action: AuditActions.OpportunityMarkLost,
                    EntityType: "Opportunity",
                    EntityId: lostOpportunityId.Value.ToString(),
                    OldValuesJson: oldOpportunityValues,
                    NewValuesJson: JsonSerializer.Serialize(newOpportunityValues),
                    MetadataJson: JsonSerializer.Serialize(new
                    {
                        ProposalId = proposal.Id,
                        Reason = proposal.RejectedReason,
                        Source = "ProposalReject"
                    })), token);
            }

            await RecordProposalMilestoneAsync(
                proposal,
                TimelineEventTypes.ProposalRejected,
                $"Proposta v{proposal.Version} recusada",
                request.markOpportunityAsLost
                    ? $"{proposal.RejectedReason} · negocio marcado como perdido"
                    : $"{proposal.RejectedReason} · negocio segue aberto",
                token);

            return dto;
        }, ct);
    }

    public async Task<ProposalDetailsDto?> CancelAsync(
        Guid id,
        ProposalCancelRequest request,
        CancellationToken ct)
    {
        var proposal = await _repo.GetByIdAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));

        await EnsureNegotiationIsOpenAsync(proposal, ct);
        proposal.Cancel(request?.reason ?? string.Empty, DateTime.UtcNow);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(
            AuditActions.ProposalCancel,
            id,
            oldValues,
            dto,
            new { Reason = proposal.CancelReason },
            ct);

        await RecordProposalMilestoneAsync(
            proposal,
            TimelineEventTypes.ProposalCancelled,
            $"Proposta v{proposal.Version} cancelada",
            proposal.CancelReason ?? MilestoneMoney(proposal),
            ct);

        return dto;
    }

    public async Task<ProposalDetailsDto?> RemoveAsync(Guid id, string? reason, CancellationToken ct)
    {
        var proposal = await _repo.GetByIdIncludingRemovedAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));

        proposal.SoftDelete(reason ?? string.Empty);
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct, includeRemoved: true) ?? MapDetails(proposal);
        await WriteAuditAsync(
            AuditActions.ProposalRemove,
            id,
            oldValues,
            dto,
            new { Reason = proposal.DeleteReason },
            ct);

        return dto;
    }

    public async Task<ProposalDetailsDto?> RestoreAsync(Guid id, CancellationToken ct)
    {
        var proposal = await _repo.GetByIdIncludingRemovedAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));

        proposal.Restore();
        await _uow.CommitAsync(ct);

        var dto = await _repo.GetDetailsByIdAsync(id, ct) ?? MapDetails(proposal);
        await WriteAuditAsync(AuditActions.ProposalRestore, id, oldValues, dto, ct);
        return dto;
    }

    public async Task<ProposalHardDeleteRefusalDto?> HardDeleteAsync(
        Guid id,
        string? reason,
        CancellationToken ct)
    {
        var proposal = await _repo.GetByIdIncludingRemovedAsync(id, tracking: true, ct);
        if (proposal is null)
            return null;

        if (string.IsNullOrWhiteSpace(reason))
            throw new ValidationException("Informe o motivo da exclusao definitiva.");

        var facts = await _repo.GetHardDeleteFactsAsync(id, ct)
            ?? throw new ValidationException("Proposta nao encontrada.");

        var blockers = ProposalHardDeletePolicy.Blockers(facts);
        if (blockers.Count > 0)
        {
            return new ProposalHardDeleteRefusalDto(
                id,
                blockers,
                "Remova a proposta (`DELETE` sem `permanent=true`): ela sai das listas e o "
                + "historico, os documentos e a auditoria continuam onde estao.");
        }

        var oldValues = JsonSerializer.Serialize(MapDetails(proposal));

        _repo.Remove(proposal);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ProposalHardDelete,
            EntityType: "Proposal",
            EntityId: id.ToString(),
            OldValuesJson: oldValues,
            MetadataJson: JsonSerializer.Serialize(new { Reason = reason.Trim() })), ct);

        return null;
    }

    private async Task ValidateUpsertAsync(ProposalUpsertRequest request, CancellationToken ct)
    {
        await _upsertValidator.ValidateAndThrowAsync(request, ct);
    }

    private async Task ValidateReferencesAsync(Guid opportunityId, ProposalUpsertRequest request, CancellationToken ct)
    {
        if (!await _repo.OpportunityExistsAsync(opportunityId, ct))
            throw new ValidationException("OpportunityId não encontrado.");

        foreach (var serviceCatalogItemId in request.items?.Select(x => x.serviceCatalogItemId).Where(x => x is not null).Distinct()
                     ?? Array.Empty<Guid?>())
        {
            if (!await _repo.ServiceCatalogItemExistsAsync(serviceCatalogItemId!.Value, ct))
                throw new ValidationException($"ServiceCatalogItemId {serviceCatalogItemId} não encontrado.");
        }
    }

    private static string MilestoneMoney(Proposal proposal) =>
        $"{proposal.Currency} {proposal.FinalPrice.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"))}";

    private async Task RecordProposalMilestoneAsync(
        Proposal proposal,
        string type,
        string title,
        string summary,
        CancellationToken ct)
    {
        var (companyId, contactId) = await _timeline.GetOpportunityContextAsync(proposal.OpportunityId, ct);

        await _timelineWriter.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Proposal,
            proposal.Id,
            type,
            title,
            Summary: summary,
            CompanyId: companyId,
            ContactId: contactId,
            OpportunityId: proposal.OpportunityId,
            Metadata: new Dictionary<string, string?>
            {
                ["proposalId"] = proposal.Id.ToString(),
                ["version"] = proposal.Version.ToString(CultureInfo.InvariantCulture),
                ["status"] = proposal.Status.ToString(),
                ["finalPrice"] = proposal.FinalPrice.ToString("0.00", CultureInfo.InvariantCulture),
                ["currency"] = proposal.Currency
            },
            SourceEventId: $"{type}:{proposal.Id}"), ct);
    }

    private async Task EnsureNoOpenDraftAsync(Guid opportunityId, CancellationToken ct)
    {
        if (await _repo.GetOpenDraftAsync(opportunityId, ct) is not { } draft)
            return;

        throw new ConflictException(
            $"Ja existe a versao v{draft.Version} em rascunho para este negocio. Envie ou "
            + "remova ela antes de abrir outra.",
            "proposal_draft_already_open");
    }

    private async Task EnsureNegotiationIsOpenAsync(Proposal proposal, CancellationToken ct)
    {
        if (await _repo.GetAcceptedVersionAsync(proposal.OpportunityId, ct) is not { } accepted)
            return;

        if (accepted.Id == proposal.Id)
            return;

        throw new ConflictException(
            $"A versao v{accepted.Version} deste negocio ja foi aceita, e o aceite encerra a "
            + "negociacao. Para vender de novo, abra outra oportunidade.",
            "proposal_negotiation_closed");
    }

    private static IReadOnlyCollection<ProposalItem> BuildItems(IReadOnlyCollection<ProposalItemRequest>? items)
    {
        return items?.Select(BuildItem).ToList()
            ?? (IReadOnlyCollection<ProposalItem>)Array.Empty<ProposalItem>();
    }

    private static ProposalItem BuildItem(ProposalItemRequest request)
    {
        var nature = ParseEnum<ProposalItemNature>(request.nature, "nature")
            ?? ProposalItemNature.OneTime;

        return nature switch
        {
            ProposalItemNature.Recurring => ProposalItem.CreateRecurring(
                request.serviceCatalogItemId,
                request.title,
                request.description,
                request.quantity,
                request.unitPrice,
                ParseEnum<OpportunityRevenueRecurrence>(request.recurrenceFrequency, "recurrenceFrequency")
                    ?? throw new ValidationException(
                        "Item recorrente precisa de `recurrenceFrequency`: sem ela o documento diz "
                        + "que o valor se repete e nao diz de quanto em quanto tempo."),
                request.recurrenceInterval ?? 1,
                request.recurrenceStartAt,
                request.recurrenceEndAt,
                request.recurrenceCycleCount),

            ProposalItemNature.NonFinancial => ProposalItem.CreateNonFinancial(
                request.title,
                request.description,
                ParseEnum<NonFinancialConsideration>(request.consideration, "consideration")
                    ?? throw new ValidationException(
                        "Item sem cobranca precisa de `consideration`: 'sem cobranca' nao pode "
                        + "significar 'sem contrapartida'."),
                request.serviceCatalogItemId),

            _ => ProposalItem.Create(
                request.serviceCatalogItemId,
                request.title,
                request.description,
                request.quantity,
                request.unitPrice),
        };
    }

    private static TEnum? ParseEnum<TEnum>(string? value, string field) where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        if (!Enum.TryParse<TEnum>(value.Trim(), ignoreCase: true, out var parsed))
        {
            throw new ValidationException(
                $"`{field}` invalido: '{value}'. Valores aceitos: "
                + string.Join(", ", Enum.GetNames<TEnum>()) + ".");
        }

        return parsed;
    }

    private static IReadOnlyCollection<ProposalSection> BuildSections(
        IReadOnlyCollection<ProposalSectionRequest>? sections)
    {
        return sections?
            .OrderBy(section => section.sortOrder)
            .Select(section => ProposalSection.Create(
                section.title,
                string.Equals(section.type, "RichText", StringComparison.OrdinalIgnoreCase)
                    ? RichTextSanitizer.Sanitize(section.content)
                    : section.content,
                section.sortOrder,
                section.isActive,
                section.type))
            .ToList()
            ?? (IReadOnlyCollection<ProposalSection>)Array.Empty<ProposalSection>();
    }

    private async Task WriteAuditAsync(string action, Guid entityId, object? oldValues, object newValues, CancellationToken ct)
    {
        await WriteAuditAsync(action, entityId, oldValues, newValues, metadata: null, ct);
    }

    private async Task WriteAuditAsync(string action, Guid entityId, object? oldValues, object newValues, object? metadata, CancellationToken ct)
    {
        await _audit.WriteAsync(new AuditWriteRequest(
            Action: action,
            EntityType: "Proposal",
            EntityId: entityId.ToString(),
            OldValuesJson: oldValues is null ? null : oldValues is string s ? s : JsonSerializer.Serialize(oldValues),
            NewValuesJson: JsonSerializer.Serialize(newValues),
            MetadataJson: metadata is null ? null : JsonSerializer.Serialize(metadata)), ct);
    }

    private async Task<ProposalDocumentSnapshot> BuildSnapshotAsync(
        ProposalDetailsDto proposal,
        CancellationToken ct)
    {
        var party = await _repo.GetDocumentPartyAsync(proposal.OpportunityId, ct)
            ?? new ProposalDocumentParty(null, null, null);

        return new ProposalDocumentSnapshot(proposal, party, DateTime.UtcNow);
    }

    private async Task<(byte[] Pdf, string FileName, string Currency, CultureInfo Culture)> BuildPdfPayloadAsync(
        ProposalDetailsDto proposal,
        string source,
        CancellationToken ct)
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        var currency = string.IsNullOrWhiteSpace(proposal.Currency) ? "BRL" : proposal.Currency;
        var snapshot = await BuildSnapshotAsync(proposal, ct);

        return (
            _documentRenderer.RenderPdf(snapshot),
            _documentRenderer.FileName(proposal.Version, source, snapshot.GeneratedAt),
            currency,
            culture);
    }

    private async Task<(Guid ProposalAttachmentId, Guid OpportunityAttachmentId)> ArchiveProposalPdfAsync(
        ProposalDetailsDto proposal,
        Guid actorUserId,
        byte[] pdf,
        string fileName,
        string source,
        string title,
        string? channel,
        CancellationToken ct)
    {
        var checksum = AttachmentPolicy.Checksum(pdf);

        var proposalFile = await _attachmentStorage.SaveAsync(
            TimelineEntityTypes.Proposal,
            proposal.Id,
            ".pdf",
            pdf,
            ct);
        var proposalAttachment = AttachmentMetadata.Create(
            TimelineEntityTypes.Proposal,
            proposal.Id,
            fileName,
            "application/pdf",
            proposalFile.SizeBytes,
            proposalFile.StorageKey,
            null,
            actorUserId,
            $"PDF de proposta gerado por {source}.",
            checksum);
        await _commercialRecords.AddAttachmentMetadataAsync(proposalAttachment, ct);

        var opportunityFile = await _attachmentStorage.SaveAsync(
            TimelineEntityTypes.Opportunity,
            proposal.OpportunityId,
            ".pdf",
            pdf,
            ct);
        var opportunityAttachment = AttachmentMetadata.Create(
            TimelineEntityTypes.Opportunity,
            proposal.OpportunityId,
            fileName,
            "application/pdf",
            opportunityFile.SizeBytes,
            opportunityFile.StorageKey,
            null,
            actorUserId,
            $"PDF da proposta {proposal.Id} gerado por {source}.",
            checksum);
        await _commercialRecords.AddAttachmentMetadataAsync(opportunityAttachment, ct);

        var timelineEvent = TimelineEvent.Create(
            TimelineEntityTypes.Opportunity,
            proposal.OpportunityId,
            TimelineEventTypes.Proposal,
            title,
            $"Proposta v{proposal.Version} arquivada no historico. Origem: {source}.",
            DateTime.UtcNow,
            actorUserId,
            channel,
            opportunityId: proposal.OpportunityId,
            attachmentId: opportunityAttachment.Id,
            metadataJson: JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["proposalId"] = proposal.Id.ToString(),
                ["proposalVersion"] = proposal.Version.ToString(CultureInfo.InvariantCulture),
                ["source"] = source,
                ["proposalAttachmentId"] = proposalAttachment.Id.ToString()
            }),

            sourceEventId: $"proposal-pdf:{proposal.Id}:{proposal.Version}:{source}");
        await _timeline.AddAsync(timelineEvent, ct);

        return (proposalAttachment.Id, opportunityAttachment.Id);
    }

    private static string BuildProposalPdfFileName(int version, string source)
    {
        return $"proposta-comercial-v{version}-{source}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf";
    }

    private async Task AddProposalNotificationAsync(Proposal proposal, string type, string title, string message, CancellationToken ct)
    {
        var opportunity = await _repo.GetOpportunityByIdAsync(proposal.OpportunityId, tracking: false, ct);
        if (opportunity?.OwnerUserId is not { } ownerId)
            return;

        await _dispatcher.DispatchAsync(new NotificationDispatchRequest(
            ownerId,
            type,
            title,
            message,
            proposal.Id,
            MetadataJson: JsonSerializer.Serialize(new
            {
                proposal.OpportunityId,
                proposal.Version,
                proposal.Status
            })), ct);

        if (type is NotificationCatalog.ProposalAccepted or NotificationCatalog.ProposalRejected)
        {
            await _dispatcher.ResolveAsync(
                "Proposal",
                proposal.Id,
                [
                    NotificationCatalog.ProposalSent,
                    NotificationCatalog.ProposalExpiring,
                    NotificationCatalog.ProposalExpired
                ],
                ct);
        }
    }

    private static string Encode(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }

    private static bool IsValidEmail(string value)
    {
        try
        {
            return new System.Net.Mail.MailAddress(value).Address.Equals(
                value,
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static ProposalDetailsDto MapDetails(Proposal proposal)
    {
        return new ProposalDetailsDto(
            proposal.Id,
            proposal.OpportunityId,
            proposal.Version,
            proposal.Status,
            proposal.ValidUntil,
            proposal.SentAt,
            proposal.AcceptedAt,
            proposal.RejectedAt,
            proposal.RejectedReason,
            proposal.Notes,
            proposal.TotalCost,
            proposal.Currency,
            proposal.MarkupPercent,
            proposal.GrossPrice,
            proposal.DiscountAmount,
            proposal.DiscountDescription,
            proposal.AdjustmentAmount,
            proposal.AdjustmentDescription,
            proposal.ShowItemUnitPrices,
            proposal.ShowItemTotals,
            proposal.ShowMarkup,
            proposal.ShowInternalCosts,
            proposal.ReturnedToDraftAt,
            proposal.ReturnToDraftReason,
            proposal.CancelledAt,
            proposal.CancelReason,
            proposal.IsDeleted,
            proposal.DeletedAt,
            proposal.DeleteReason,
            proposal.FinalPrice,
            proposal.Total,
            proposal.CreatedAt,
            proposal.UpdatedAt,
            proposal.RowVersion,
            proposal.Items.OrderBy(x => x.SortOrder).Select(x => new ProposalItemDto(
                x.Id,
                x.ServiceCatalogItemId,
                x.ServiceCatalogName,
                x.Title,
                x.Description,
                x.Quantity,
                x.UnitPrice,
                x.Total,
                x.Nature.ToString(),
                x.ServiceCatalogCode,
                x.RecurrenceFrequency?.ToString(),
                x.RecurrenceInterval,
                x.RecurrenceStartAt,
                x.RecurrenceEndAt,
                x.RecurrenceCycleCount,
                x.IsIndefinite,
                x.Consideration?.ToString())).ToList(),
            proposal.Sections
                .OrderBy(section => section.SortOrder)
                .Select(section => new ProposalSectionDto(
                    section.Id,
                    section.Title,
                    section.Content,
                    section.SortOrder,
                    section.IsActive,
                    section.Type))
                .ToList());
    }
}
