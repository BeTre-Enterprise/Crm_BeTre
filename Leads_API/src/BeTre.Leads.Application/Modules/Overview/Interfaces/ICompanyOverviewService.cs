using BeTre.Leads.Application.Modules.Overview.Dtos;

namespace BeTre.Leads.Application.Modules.Overview.Interfaces;

public interface ICompanyOverviewService
{
    Task<CompanyOverviewDto?> GetAsync(Guid companyId, CancellationToken ct);
}

public interface ICompanyOverviewRepository
{
    Task<CompanyOverviewDto?> GetAsync(Guid companyId, int listSize, CancellationToken ct);
}

public interface IContactOverviewService
{
    Task<ContactOverviewDto?> GetAsync(Guid contactId, CancellationToken ct);
}

public interface IContactOverviewRepository
{
    Task<ContactOverviewDto?> GetAsync(Guid contactId, int listSize, CancellationToken ct);
}

public interface IOpportunityOverviewService
{
    Task<OpportunityOverviewDto?> GetAsync(Guid opportunityId, CancellationToken ct);
}

public interface IOpportunityOverviewRepository
{
    Task<OpportunityOverviewDto?> GetAsync(Guid opportunityId, int listSize, CancellationToken ct);
}
