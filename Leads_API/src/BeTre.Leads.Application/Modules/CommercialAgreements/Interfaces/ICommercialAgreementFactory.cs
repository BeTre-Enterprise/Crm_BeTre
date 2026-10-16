using BeTre.Leads.Domain.CommercialAgreements;
using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Application.Modules.CommercialAgreements.Interfaces;

public interface ICommercialAgreementFactory
{

    Task<Guid?> EnsureForAcceptedProposalAsync(
        Proposal proposal,
        CommercialAgreementAcceptanceMethod method,
        string? acceptanceContext,
        CancellationToken ct);
}
