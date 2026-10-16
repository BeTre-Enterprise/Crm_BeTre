using BeTre.Leads.Application.Modules.WorkQueue.Dtos;

namespace BeTre.Leads.Application.Modules.WorkQueue.Interfaces;

public interface IWorkQueueService
{

    Task<WorkQueueResponse> GetAsync(
        Guid ownerId,
        IReadOnlyCollection<string> roles,
        WorkQueueRequest request,
        CancellationToken ct);
}
