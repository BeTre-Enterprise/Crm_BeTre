using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Activities.Dtos;

namespace BeTre.Leads.Application.Modules.Activities.Interfaces;

public interface IActivityService
{
    Task<PagedResult<ActivityDto>> SearchAsync(ActivityListRequest request, CancellationToken ct);
    Task<MyAgendaResponse> SearchMyAgendaAsync(Guid userId, bool canViewAllOwners, MyAgendaRequest request, CancellationToken ct);
    Task<ActivityDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ActivityDto> CreateAsync(ActivityUpsertRequest request, CancellationToken ct);
    Task<ActivityDto?> UpdateAsync(Guid id, ActivityUpsertRequest request, CancellationToken ct);
    Task<ActivityDto?> StartAsync(Guid id, CancellationToken ct);
    Task<ActivityDto?> CompleteAsync(Guid id, ActivityCompleteRequest request, Guid? actorUserId, CancellationToken ct);
    Task<ActivityDto?> CancelAsync(Guid id, ActivityCancelRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);
}
