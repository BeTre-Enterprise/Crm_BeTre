using BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;
using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Application.Modules.CommercialAgreements;

public sealed class CommercialAgreementFactory : ICommercialAgreementFactory
{
    private readonly ICommercialAgreementRepository _repo;

    public CommercialAgreementFactory(ICommercialAgreementRepository repo)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    }

    public async Task<Guid?> EnsureForAcceptedProposalAsync(
        Proposal proposal,
        CommercialAgreementAcceptanceMethod method,
        string? acceptanceContext,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(proposal);

        if (await _repo.ExistsForProposalAsync(proposal.Id, ct))
            return null;

        var context = await _repo.GetClosingContextAsync(proposal.OpportunityId, ct);
        if (context is not { } closing)
            return null;

        var agreement = CommercialAgreement.FromAcceptedProposal(
            proposal,
            await _repo.GetProposalIdentityAsync(proposal.OpportunityId, proposal.Id, ct),
            closing.CompanyId,
            closing.CompanyName,
            closing.OwnerUserId,
            closing.OwnerName,
            method,
            acceptanceContext,
            await _repo.GetPartiesAsync(proposal.OpportunityId, ct));

        await _repo.AddAsync(agreement, ct);
        return agreement.Id;
    }
}
