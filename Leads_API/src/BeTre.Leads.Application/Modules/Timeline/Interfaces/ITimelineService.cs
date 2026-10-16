using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;

namespace BeTre.Leads.Application.Modules.Timeline.Interfaces;

public interface ITimelineService
{
    Task<PagedResult<TimelineItem>> SearchAsync(TimelineQueryRequest request, CancellationToken ct);

    Task<OpportunityTimelineEventDto> CreateOpportunityEventAsync(Guid opportunityId, Guid actorUserId, OpportunityTimelineEventCreateRequest request, CancellationToken ct);

    Task<TimelineItem> AppendAsync(TimelineAppendRequest request, CancellationToken ct);
}
