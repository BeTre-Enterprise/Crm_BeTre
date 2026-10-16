using BeTre.Leads.Application.Modules.Proposals.Dtos;

namespace BeTre.Leads.Application.Modules.Proposals.Documents;

public sealed record ProposalDocumentParty(
    string? CompanyName,
    string? ContactName,
    string? OpportunityTitle);

public sealed record ProposalDocumentSnapshot(
    ProposalDetailsDto Proposal,
    ProposalDocumentParty Client,
    DateTime GeneratedAt);
