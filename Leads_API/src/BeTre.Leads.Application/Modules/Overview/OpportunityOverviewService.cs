using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;

namespace BeTre.Leads.Application.Modules.Overview;

public sealed class OpportunityOverviewService : IOpportunityOverviewService
{

    public const int StageHistorySize = 20;

    private readonly IOpportunityOverviewRepository _repo;

    public OpportunityOverviewService(IOpportunityOverviewRepository repo)
    {
        _repo = repo;
    }

    public Task<OpportunityOverviewDto?> GetAsync(Guid opportunityId, CancellationToken ct)
    {
        return _repo.GetAsync(opportunityId, CompanyOverviewService.ListSize, ct);
    }
}
