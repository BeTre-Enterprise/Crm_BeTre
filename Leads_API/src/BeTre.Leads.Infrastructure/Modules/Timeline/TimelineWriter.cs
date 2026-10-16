using System.Security.Claims;
using System.Text.Json;
using BeTre.Leads.Application.Modules.Timeline.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Timeline;

internal sealed class TimelineWriter : ITimelineWriter
{
    private readonly LeadsDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TimelineWriter(LeadsDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task RecordAsync(TimelineAppendRequest request, CancellationToken ct)
    {

        if (request.SourceEventId is { Length: > 0 } sourceEventId &&
            await _db.TimelineEvents.AnyAsync(x => x.SourceEventId == sourceEventId, ct))
        {
            return;
        }

        var actorUserId = request.ActorUserId ?? TryGetUserId(_httpContextAccessor.HttpContext?.User);

        var timelineEvent = TimelineEvent.Create(
            request.SubjectType,
            request.SubjectId,
            request.Type,
            request.Title,
            request.Summary,
            request.OccurredAt,
            actorUserId,
            request.Channel,
            request.LeadId,
            request.CompanyId,
            request.ContactId,
            request.OpportunityId,
            request.AttachmentId,
            request.Metadata is null ? null : JsonSerializer.Serialize(request.Metadata),
            request.IsSensitive,
            request.SourceEventId);

        _db.TimelineEvents.Add(timelineEvent);
        await _db.SaveChangesAsync(ct);
    }

    private static Guid? TryGetUserId(ClaimsPrincipal? user)
    {
        var value = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
