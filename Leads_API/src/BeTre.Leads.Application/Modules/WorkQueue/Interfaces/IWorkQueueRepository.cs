using BeTre.Leads.Application.Modules.WorkQueue.Dtos;

namespace BeTre.Leads.Application.Modules.WorkQueue.Interfaces;

public sealed record WorkQueueSources(
    bool Activities,
    bool Leads,
    bool Opportunities,
    bool Proposals)
{
    public bool Any => Activities || Leads || Opportunities || Proposals;
}

public sealed record WorkQueueWindow(
    DateTime NowUtc,
    DateTime TodayStartUtc,
    DateTime TomorrowStartUtc);

public interface IWorkQueueRepository
{
    Task<IReadOnlyList<WorkQueueItemDto>> CollectAsync(
        Guid ownerId,
        WorkQueueSources sources,
        WorkQueueWindow window,
        CancellationToken ct);
}
