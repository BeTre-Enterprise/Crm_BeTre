using BeTre.Leads.Application.Modules.Crm.Dtos;

namespace BeTre.Leads.Application.Modules.Crm.Interfaces;

public interface ICrmDashboardRepository
{
    Task<CrmOverviewDto> GetOverviewAsync(CrmDashboardQueryRequest request, CancellationToken ct);

    Task<CrmMyWorkDto> GetMyWorkAsync(Guid ownerId, CrmDashboardQueryRequest request, CancellationToken ct);
}
