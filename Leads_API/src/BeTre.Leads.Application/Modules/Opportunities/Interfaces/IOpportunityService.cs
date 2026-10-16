using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Opportunities.Dtos;

namespace BeTre.Leads.Application.Modules.Opportunities.Interfaces;

public interface IOpportunityService
{
    Task<PagedResult<OpportunityDto>> SearchAsync(OpportunityListRequest request, CancellationToken ct);
    Task<OpportunityBoardDto> GetBoardAsync(OpportunityBoardRequest request, OwnershipScope scope, Guid userId, CancellationToken ct);
    Task<IReadOnlyCollection<OpportunityStageHistoryDto>?> GetStageHistoryAsync(Guid id, CancellationToken ct);
    Task<OpportunityDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<OpportunityDto> CreateAsync(OpportunityUpsertRequest request, CancellationToken ct);
    Task<OpportunityDto?> UpdateAsync(Guid id, OpportunityUpsertRequest request, CancellationToken ct);
    Task<OpportunityDto?> MoveStageAsync(Guid id, MoveOpportunityStageRequest request, Guid? changedByUserId, CancellationToken ct);
    Task<OpportunityDto?> MarkWonAsync(Guid id, MarkOpportunityWonRequest request, CancellationToken ct);
    Task<OpportunityDto?> MarkLostAsync(Guid id, MarkOpportunityLostRequest request, CancellationToken ct);
    Task<OpportunityDto?> ReopenAsync(Guid id, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
