namespace BeTre.Leads.Application.Modules.Proposals.Sharing;

public interface IProposalShareService
{
    Task<ProposalShareLinkCreatedDto?> CreateAsync(
        Guid proposalId,
        ProposalShareLinkCreateRequest request,
        Guid? actorUserId,
        CancellationToken ct);

    Task<ProposalShareLinkStatusDto?> GetStatusAsync(Guid proposalId, CancellationToken ct);

    Task<ProposalShareLinkStatusDto?> RevokeAsync(
        Guid proposalId,
        ProposalShareLinkRevokeRequest request,
        CancellationToken ct);

    Task<PublicProposalDto?> ViewAsync(string token, CancellationToken ct);

    Task<string?> ViewHtmlAsync(string token, CancellationToken ct);

    Task<PublicProposalDecisionResultDto?> DecideAsync(
        string token,
        Domain.Proposals.Sharing.ProposalShareDecision decision,
        PublicProposalDecisionRequest request,
        CancellationToken ct);
}
