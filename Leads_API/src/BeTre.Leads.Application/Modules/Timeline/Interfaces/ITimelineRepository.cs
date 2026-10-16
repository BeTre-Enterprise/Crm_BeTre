using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Timeline;

namespace BeTre.Leads.Application.Modules.Timeline.Interfaces;

public interface ITimelineRepository
{
    Task<PagedResult<TimelineItem>> SearchAsync(TimelineQueryRequest request, CancellationToken ct);

    Task<TimelineEvent?> FindBySourceEventIdAsync(string sourceEventId, CancellationToken ct);

    Task AddAsync(TimelineEvent timelineEvent, CancellationToken ct);

    Task<TimelineItem?> GetItemAsync(Guid id, CancellationToken ct);

    Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> AttachmentExistsForOpportunityAsync(Guid attachmentId, Guid opportunityId, CancellationToken ct);

    Task<(Guid? CompanyId, Guid? ContactId)> GetOpportunityContextAsync(Guid opportunityId, CancellationToken ct);
}
