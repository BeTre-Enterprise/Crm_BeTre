using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Proposals.Documents;
using BeTre.Leads.Application.Modules.Proposals.Dtos;
using BeTre.Leads.Domain.Estimates;
using BeTre.Leads.Domain.Opportunities;
using BeTre.Leads.Domain.Proposals;

namespace BeTre.Leads.Application.Modules.Proposals.Interfaces;

public interface IProposalRepository
{
    Task AddAsync(Proposal proposal, CancellationToken ct);
    Task<PagedResult<ProposalDto>> SearchAsync(ProposalListRequest request, CancellationToken ct);
    Task<Proposal?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);

    Task<Proposal?> GetByIdIncludingRemovedAsync(Guid id, bool tracking, CancellationToken ct);

    Task<ProposalHardDeleteFacts?> GetHardDeleteFactsAsync(Guid id, CancellationToken ct);

    void Remove(Proposal proposal);
    Task<Opportunity?> GetOpportunityByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<ProposalDetailsDto?> GetDetailsByIdAsync(Guid id, CancellationToken ct, bool includeRemoved = false);
    Task<int> GetNextVersionAsync(Guid opportunityId, CancellationToken ct);

    Task<(Guid Id, int Version)?> GetAcceptedVersionAsync(Guid opportunityId, CancellationToken ct);

    Task<(Guid Id, int Version)?> GetOpenDraftAsync(Guid opportunityId, CancellationToken ct);

    Task<IReadOnlyList<ProposalVersionSummaryDto>> GetVersionSummariesAsync(Guid opportunityId, CancellationToken ct);

    Task<ProposalDocumentParty?> GetDocumentPartyAsync(Guid opportunityId, CancellationToken ct);

    Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct);
    Task<bool> ServiceCatalogItemExistsAsync(Guid id, CancellationToken ct);
    Task<Estimate?> GetEstimateByIdAsync(Guid id, CancellationToken ct);
    void RemoveChildren(Proposal proposal);
    void ClearTracking();
    void MarkChildrenAdded(Proposal proposal);
}
