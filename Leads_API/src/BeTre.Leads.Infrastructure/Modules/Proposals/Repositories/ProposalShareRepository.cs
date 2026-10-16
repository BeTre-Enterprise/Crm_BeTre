using BeTre.Leads.Application.Modules.Proposals.Sharing;
using BeTre.Leads.Domain.Proposals;
using BeTre.Leads.Domain.Proposals.Sharing;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Proposals.Repositories;

public sealed class ProposalShareRepository : IProposalShareRepository
{
    private readonly LeadsDbContext _ctx;

    public ProposalShareRepository(LeadsDbContext ctx)
    {
        _ctx = ctx ?? throw new ArgumentNullException(nameof(ctx));
    }

    public Task AddAsync(ProposalShareLink link, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(link);
        return _ctx.ProposalShareLinks.AddAsync(link, ct).AsTask();
    }

    public Task<ProposalShareLink?> GetByProposalAsync(Guid proposalId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? _ctx.ProposalShareLinks.AsQueryable()
            : _ctx.ProposalShareLinks.AsNoTracking();

        return query
            .Where(x => x.ProposalId == proposalId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public Task<ProposalShareLink?> GetByTokenHashAsync(string tokenHash, CancellationToken ct) =>
        _ctx.ProposalShareLinks.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);

    public Task<Proposal?> GetProposalAsync(Guid proposalId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? _ctx.Proposals.IgnoreQueryFilters().AsQueryable()
            : _ctx.Proposals.IgnoreQueryFilters().AsNoTracking();

        return query
            .Include(x => x.Items)
            .Include(x => x.Sections)
            .SingleOrDefaultAsync(x => x.Id == proposalId, ct);
    }

    public Task<string?> GetCompanyNameAsync(Guid opportunityId, CancellationToken ct) =>
        (from opportunity in _ctx.Opportunities.AsNoTracking()
         join company in _ctx.Companies.AsNoTracking() on opportunity.CompanyId equals company.Id
         where opportunity.Id == opportunityId
         select company.Name)
        .SingleOrDefaultAsync(ct);
}
