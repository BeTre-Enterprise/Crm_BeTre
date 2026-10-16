using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;

namespace BeTre.Leads.Application.Modules.Overview;

public sealed class CompanyOverviewService : ICompanyOverviewService
{

    public const int ListSize = 5;

    private readonly ICompanyOverviewRepository _repo;

    public CompanyOverviewService(ICompanyOverviewRepository repo)
    {
        _repo = repo;
    }

    public Task<CompanyOverviewDto?> GetAsync(Guid companyId, CancellationToken ct)
    {
        return _repo.GetAsync(companyId, ListSize, ct);
    }
}
