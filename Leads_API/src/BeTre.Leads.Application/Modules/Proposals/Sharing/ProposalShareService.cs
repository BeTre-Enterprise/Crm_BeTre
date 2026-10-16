using System.Text.Json;
using BeTre.Leads.Application.Audit;
using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Contracts;
using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Application.Modules.Proposals.Interfaces;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Proposals.Sharing;
using BeTre.Leads.Domain.Shared.Exceptions;
using BeTre.Leads.Domain.Timeline;
using FluentValidation;

namespace BeTre.Leads.Application.Modules.Proposals.Sharing;

public sealed class ProposalShareService : IProposalShareService
{
    private const int DefaultExpirationDays = 30;
    private const int MaxExpirationDays = 180;

    private readonly IProposalShareRepository _repo;
    private readonly IProposalRepository _proposals;
    private readonly IProposalDocumentRenderer _renderer;
    private readonly ICommercialAgreementFactory _agreements;
    private readonly ITimelineWriter _timeline;
    private readonly IUnitOfWork _uow;
    private readonly IAuditWriter _audit;
    private readonly IFrontendUrlProvider _urls;

    public ProposalShareService(
        IProposalShareRepository repo,
        IProposalRepository proposals,
        IProposalDocumentRenderer renderer,
        ICommercialAgreementFactory agreements,
        ITimelineWriter timeline,
        IUnitOfWork uow,
        IAuditWriter audit,
        IFrontendUrlProvider urls)
    {
        _repo = repo;
        _proposals = proposals;
        _renderer = renderer;
        _agreements = agreements;
        _timeline = timeline;
        _uow = uow;
        _audit = audit;
        _urls = urls;
    }

    public async Task<ProposalShareLinkCreatedDto?> CreateAsync(
        Guid proposalId,
        ProposalShareLinkCreateRequest request,
        Guid? actorUserId,
        CancellationToken ct)
    {
        var proposal = await _repo.GetProposalAsync(proposalId, tracking: false, ct);
        if (proposal is null)
            return null;

        if (proposal.Status == ProposalStatus.Draft)
        {
            throw new DomainException(
                "Envie a proposta antes de gerar o link: rascunho e documento em montagem, e o "
                + "cliente leria uma versao que ninguem decidiu apresentar.");
        }

        var now = DateTime.UtcNow;
        var days = Math.Clamp(request?.expiresInDays ?? DefaultExpirationDays, 1, MaxExpirationDays);

        if (await _repo.GetByProposalAsync(proposalId, tracking: true, ct) is { } previous)
            previous.Revoke("Substituido por um link novo", now);

        var (token, hash) = ProposalShareToken.Generate();
        var link = ProposalShareLink.Create(proposalId, hash, now.AddDays(days), actorUserId, now);

        await _repo.AddAsync(link, ct);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ProposalShareLinkCreate,
            EntityType: "Proposal",
            EntityId: proposalId.ToString(),
            NewValuesJson: JsonSerializer.Serialize(new { link.ExpiresAt, link.CreatedAt })), ct);

        return new ProposalShareLinkCreatedDto(
            token,
            _urls.BuildProposalShareUrl(token),
            link.ExpiresAt,
            link.CreatedAt);
    }

    public async Task<ProposalShareLinkStatusDto?> GetStatusAsync(Guid proposalId, CancellationToken ct)
    {
        var link = await _repo.GetByProposalAsync(proposalId, tracking: false, ct);
        return link is null ? null : MapStatus(link);
    }

    public async Task<ProposalShareLinkStatusDto?> RevokeAsync(
        Guid proposalId,
        ProposalShareLinkRevokeRequest request,
        CancellationToken ct)
    {
        var link = await _repo.GetByProposalAsync(proposalId, tracking: true, ct);
        if (link is null)
            return null;

        link.Revoke(request?.reason, DateTime.UtcNow);
        await _uow.CommitAsync(ct);

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: AuditActions.ProposalShareLinkRevoke,
            EntityType: "Proposal",
            EntityId: proposalId.ToString(),
            NewValuesJson: JsonSerializer.Serialize(new { link.RevokedAt, link.RevokedReason })), ct);

        return MapStatus(link);
    }

    public async Task<PublicProposalDto?> ViewAsync(string token, CancellationToken ct)
    {
        var resolved = await ResolveAsync(token, tracking: true, ct);
        if (resolved is not var (link, proposal))
            return null;

        link.RegisterView(DateTime.UtcNow);
        await _uow.CommitAsync(ct);

        return await BuildPublicViewAsync(proposal, ct);
    }

    public async Task<string?> ViewHtmlAsync(string token, CancellationToken ct)
    {
        var resolved = await ResolveAsync(token, tracking: false, ct);
        if (resolved is not var (_, proposal))
            return null;

        var details = await _proposals.GetDetailsByIdAsync(proposal.Id, ct, includeRemoved: true);
        if (details is null)
            return null;

        var companyName = await _repo.GetCompanyNameAsync(proposal.OpportunityId, ct);

        return _renderer.RenderHtml(new ProposalDocumentSnapshot(
            details,
            new ProposalDocumentParty(companyName, null, null),
            DateTime.UtcNow));
    }

    public async Task<PublicProposalDecisionResultDto?> DecideAsync(
        string token,
        ProposalShareDecision decision,
        PublicProposalDecisionRequest request,
        CancellationToken ct)
    {
        var resolved = await ResolveAsync(token, tracking: true, ct);
        if (resolved is not var (link, proposal))
            return null;

        if (request is null)
            throw new ValidationException("Informe nome e e-mail para registrar a decisao.");

        if (link.IsDecided)
        {
            return new PublicProposalDecisionResultDto(
                link.Decision!.Value.ToString(),
                link.DecidedAt!.Value,
                "Esta proposta ja foi respondida. Obrigado!");
        }

        var now = DateTime.UtcNow;

        if (decision == ProposalShareDecision.Rejected && string.IsNullOrWhiteSpace(request.comment))
            throw new ValidationException("Informe o motivo da recusa.");

        if (decision == ProposalShareDecision.Accepted)
            proposal.Accept(now);
        else
            proposal.Reject(request.comment!, now);

        link.RegisterDecision(decision, request.name, request.email, request.comment, now);

        Guid? agreementId = null;
        if (decision == ProposalShareDecision.Accepted)
        {
            agreementId = await _agreements.EnsureForAcceptedProposalAsync(
                proposal,
                CommercialAgreementAcceptanceMethod.PublicLink,
                $"{link.DecidedByName} <{link.DecidedByEmail}>",
                ct);
        }

        await _uow.CommitAsync(ct);

        await RecordDecisionTrailAsync(link, proposal, decision, agreementId, ct);

        return new PublicProposalDecisionResultDto(
            decision.ToString(),
            now,
            decision == ProposalShareDecision.Accepted
                ? "Proposta aceita. Obrigado! Nossa equipe entrara em contato."
                : "Recebemos sua resposta. Obrigado pelo retorno.");
    }

    private async Task<(ProposalShareLink Link, Proposal Proposal)?> ResolveAsync(
        string token,
        bool tracking,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 128)
            return null;

        var link = await _repo.GetByTokenHashAsync(ProposalShareToken.Hash(token), ct);
        if (link is null || !link.IsOpen(DateTime.UtcNow))
            return null;

        var proposal = await _repo.GetProposalAsync(link.ProposalId, tracking, ct);
        if (proposal is null || proposal.Status == ProposalStatus.Draft)
            return null;

        return (link, proposal);
    }

    private async Task<PublicProposalDto> BuildPublicViewAsync(Proposal proposal, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var effective = proposal.EffectiveStatus(now);
        var companyName = await _repo.GetCompanyNameAsync(proposal.OpportunityId, ct);

        return new PublicProposalDto(
            companyName ?? "",
            proposal.Version,
            effective.ToString(),
            proposal.ValidUntil,
            effective == ProposalStatus.Expired,
            effective == ProposalStatus.Sent,
            proposal.Currency,
            proposal.FinalPrice,
            proposal.ShowItemUnitPrices,
            proposal.ShowItemTotals,
            proposal.Notes,
            proposal.Items
                .OrderBy(x => x.SortOrder)
                .Select(x => new PublicProposalItemDto(
                    x.Title,
                    x.Description,
                    x.Nature.ToString(),
                    x.Quantity,
                    x.UnitPrice,
                    x.Total,
                    x.RecurrenceFrequency?.ToString(),
                    x.RecurrenceInterval,
                    x.RecurrenceCycleCount,
                    x.IsIndefinite,
                    x.Consideration?.ToString()))
                .ToList(),
            proposal.Sections
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => new PublicProposalSectionDto(x.Title, x.Content))
                .ToList());
    }

    private async Task RecordDecisionTrailAsync(
        ProposalShareLink link,
        Proposal proposal,
        ProposalShareDecision decision,
        Guid? agreementId,
        CancellationToken ct)
    {
        var accepted = decision == ProposalShareDecision.Accepted;

        await _audit.WriteAsync(new AuditWriteRequest(
            Action: accepted ? AuditActions.ProposalAccept : AuditActions.ProposalReject,
            EntityType: "Proposal",
            EntityId: proposal.Id.ToString(),
            NewValuesJson: JsonSerializer.Serialize(new
            {
                proposal.Status,
                proposal.AcceptedAt,
                proposal.RejectedAt,
                proposal.RejectedReason
            }),
            MetadataJson: JsonSerializer.Serialize(new
            {
                Source = "PublicLink",
                link.DecidedByName,
                link.DecidedByEmail,
                AgreementId = agreementId
            })), ct);

        await _timeline.RecordAsync(new TimelineAppendRequest(
            TimelineEntityTypes.Proposal,
            proposal.Id,
            accepted ? TimelineEventTypes.ProposalAccepted : TimelineEventTypes.ProposalRejected,
            accepted
                ? $"Proposta v{proposal.Version} aceita pelo cliente"
                : $"Proposta v{proposal.Version} recusada pelo cliente",
            Summary: $"{link.DecidedByName} respondeu pelo link publico.",
            OpportunityId: proposal.OpportunityId,
            Channel: "PublicLink",
            Metadata: new Dictionary<string, string?>
            {
                ["proposalId"] = proposal.Id.ToString(),
                ["version"] = proposal.Version.ToString(),
                ["decidedBy"] = link.DecidedByName,
                ["source"] = "PublicLink"
            },
            SourceEventId: $"proposal-link-decision:{link.Id}"), ct);
    }

    private static ProposalShareLinkStatusDto MapStatus(ProposalShareLink link) =>
        new(
            link.ProposalId,
            link.CreatedAt,
            link.ExpiresAt,
            link.IsOpen(DateTime.UtcNow),
            link.RevokedAt,
            link.RevokedReason,
            link.ViewCount,
            link.LastViewedAt,
            link.Decision?.ToString(),
            link.DecidedAt,
            link.DecidedByName,
            link.DecidedByEmail,
            link.DecisionComment);
}
