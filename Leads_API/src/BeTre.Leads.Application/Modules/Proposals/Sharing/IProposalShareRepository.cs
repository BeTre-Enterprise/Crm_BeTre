using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Proposals.Sharing;

namespace BeTre.Leads.Application.Modules.Proposals.Sharing;

public interface IProposalShareRepository
{
    Task AddAsync(ProposalShareLink link, CancellationToken ct);

    Task<ProposalShareLink?> GetByProposalAsync(Guid proposalId, bool tracking, CancellationToken ct);

    Task<ProposalShareLink?> GetByTokenHashAsync(string tokenHash, CancellationToken ct);

    Task<Proposal?> GetProposalAsync(Guid proposalId, bool tracking, CancellationToken ct);

    Task<string?> GetCompanyNameAsync(Guid opportunityId, CancellationToken ct);
}
