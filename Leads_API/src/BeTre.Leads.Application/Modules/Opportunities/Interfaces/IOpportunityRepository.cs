using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;
using BeTre.Leads.Domain.Opportunities;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityRepository
{
    Task AddAsync(Opportunity opportunity, CancellationToken ct);
    Task<PagedResult<OpportunityDto>> SearchAsync(OpportunityListRequest request, CancellationToken ct);
    Task<OpportunityBoardDto> GetBoardAsync(OpportunityBoardRequest request, OwnershipScope scope, Guid userId, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStageHistoryDto>> GetStageHistoryAsync(Guid opportunityId, CancellationToken ct);
    Task<Opportunity?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);
    Task<OpportunityDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task AddStageHistoryAsync(OpportunityStageHistory history, CancellationToken ct);
    Task<bool> CompanyExistsAsync(Guid companyId, CancellationToken ct);
    Task<bool> ContactBelongsToCompanyAsync(Guid contactId, Guid companyId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> CategoryExistsAsync(Guid categoryId, CancellationToken ct);
}
