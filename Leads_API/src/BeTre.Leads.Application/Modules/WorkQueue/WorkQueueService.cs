using BeTre.Leads.Application.Auth;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.WorkQueue.Dtos;
using BeTre.Leads.Application.Modules.WorkQueue.Interfaces;
using BeTre.Leads.Application.Common.Time;

namespace BeTre.Leads.Application.Modules.WorkQueue;

public sealed class WorkQueueService : IWorkQueueService
{
    private readonly IWorkQueueRepository _repository;

    public WorkQueueService(IWorkQueueRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<WorkQueueResponse> GetAsync(
        Guid ownerId,
        IReadOnlyCollection<string> roles,
        WorkQueueRequest request,
        CancellationToken ct)
    {
        if (ownerId == Guid.Empty)
            throw new ArgumentException("OwnerId invalido.", nameof(ownerId));

        ArgumentNullException.ThrowIfNull(roles);

        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);
        var window = ResolveWindow(request.timeZone);
        var sources = ResolveSources(roles);

        var collected = sources.Any
            ? await _repository.CollectAsync(ownerId, sources, window, ct)
            : [];

        var ranked = WorkQueueRanking.Order(collected);

        var countsByType = ranked
            .GroupBy(x => x.Type)
            .Select(g => new WorkQueueTypeCountDto(g.Key, g.Count()))
            .OrderBy(x => x.type)
            .ToList();

        var filtered = ranked
            .Where(x => request.type is null || x.Type == request.type)
            .Where(x => request.minSeverity is null || x.Severity >= request.minSeverity)
            .ToList();

        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var isTruncated = countsByType.Any(x => x.count >= WorkQueueRanking.MaxItemsPerSource);

        return new WorkQueueResponse(
            items,
            filtered.Count,
            page,
            pageSize,
            window.NowUtc,
            ownerId,
            countsByType,
            isTruncated);
    }

    private static WorkQueueSources ResolveSources(IReadOnlyCollection<string> roles)
    {
        return new WorkQueueSources(
            Activities: RoleCapabilityMatrix.Allows(roles, Capabilities.ActivitiesRead),
            Leads: RoleCapabilityMatrix.Allows(roles, Capabilities.LeadsRead),
            Opportunities: RoleCapabilityMatrix.Allows(roles, Capabilities.OpportunitiesRead),
            Proposals: RoleCapabilityMatrix.Allows(roles, Capabilities.ProposalsRead));
    }

    private static WorkQueueWindow ResolveWindow(string? timeZoneId)
    {
        var nowUtc = DateTime.UtcNow;
        var timeZone = CrmTimeZone.Resolve(timeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, timeZone);
        var localToday = DateTime.SpecifyKind(localNow.Date, DateTimeKind.Unspecified);

        return new WorkQueueWindow(
            nowUtc,
            TimeZoneInfo.ConvertTimeToUtc(localToday, timeZone),
            TimeZoneInfo.ConvertTimeToUtc(localToday.AddDays(1), timeZone));
    }

}
