using BeTre.Leads.Application.Modules.Timeline.Dtos;

namespace BeTre.Leads.Application.Modules.Timeline.Contracts;

public interface ITimelineWriter
{
    Task RecordAsync(TimelineAppendRequest request, CancellationToken ct);
}
