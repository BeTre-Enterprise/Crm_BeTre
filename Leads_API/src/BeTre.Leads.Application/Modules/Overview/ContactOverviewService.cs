using BeTre.Leads.Application.Modules.Overview.Dtos;
using BeTre.Leads.Application.Modules.Overview.Interfaces;

namespace BeTre.Leads.Application.Modules.Overview;

public sealed class ContactOverviewService : IContactOverviewService
{
    private readonly IContactOverviewRepository _repo;

    public ContactOverviewService(IContactOverviewRepository repo)
    {
        _repo = repo;
    }

    public Task<ContactOverviewDto?> GetAsync(Guid contactId, CancellationToken ct)
    {
        return _repo.GetAsync(contactId, CompanyOverviewService.ListSize, ct);
    }
}
