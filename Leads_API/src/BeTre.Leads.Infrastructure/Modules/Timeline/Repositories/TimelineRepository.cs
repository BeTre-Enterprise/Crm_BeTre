using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Timeline.Dtos;
using BeTre.Leads.Application.Modules.Timeline.Interfaces;
using BeTre.Leads.Domain.Timeline;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BeTre.Leads.Infrastructure.Modules.Timeline.Repositories;

public sealed class TimelineRepository : ITimelineRepository
{
    private readonly LeadsDbContext _ctx;

    public TimelineRepository(LeadsDbContext ctx)
    {
        _ctx = ctx;
    }

    public async Task<PagedResult<TimelineItem>> SearchAsync(TimelineQueryRequest request, CancellationToken ct)
    {
        var query = Filter(request);

        var total = await query.CountAsync(ct);

        var rows = await Project(query
                .OrderByDescending(x => x.OccurredAt)
                .ThenByDescending(x => x.CreatedAt)
                .Skip((request.page - 1) * request.pageSize)
                .Take(request.pageSize))
            .ToArrayAsync(ct);

        return new PagedResult<TimelineItem>([.. rows.Select(Map)], total, request.page, request.pageSize);
    }

    public Task<TimelineEvent?> FindBySourceEventIdAsync(string sourceEventId, CancellationToken ct)
    {
        return _ctx.TimelineEvents.AsNoTracking()
            .SingleOrDefaultAsync(x => x.SourceEventId == sourceEventId, ct);
    }

    public Task AddAsync(TimelineEvent timelineEvent, CancellationToken ct)
    {
        return _ctx.TimelineEvents.AddAsync(timelineEvent, ct).AsTask();
    }

    public async Task<TimelineItem?> GetItemAsync(Guid id, CancellationToken ct)
    {
        var row = await Project(_ctx.TimelineEvents.AsNoTracking().Where(x => x.Id == id))
            .SingleOrDefaultAsync(ct);

        return row is null ? null : Map(row);
    }

    public Task<bool> OpportunityExistsAsync(Guid opportunityId, CancellationToken ct)
    {
        return _ctx.Opportunities.AnyAsync(x => x.Id == opportunityId && !x.IsDeleted, ct);
    }

    public Task<bool> UserExistsAsync(Guid userId, CancellationToken ct)
    {
        return _ctx.Users.AnyAsync(x => x.Id == userId, ct);
    }

    public Task<bool> AttachmentExistsForOpportunityAsync(Guid attachmentId, Guid opportunityId, CancellationToken ct)
    {
        return _ctx.AttachmentMetadata.AnyAsync(x =>
            x.Id == attachmentId &&
            x.EntityType == TimelineEntityTypes.Opportunity &&
            x.EntityId == opportunityId,
            ct);
    }

    public async Task<(Guid? CompanyId, Guid? ContactId)> GetOpportunityContextAsync(Guid opportunityId, CancellationToken ct)
    {
        var context = await _ctx.Opportunities.AsNoTracking()
            .Where(x => x.Id == opportunityId)
            .Select(x => new { x.CompanyId, ContactId = x.PrimaryContactId })
            .SingleOrDefaultAsync(ct);

        return (context?.CompanyId, context?.ContactId);
    }

    private IQueryable<TimelineEvent> Filter(TimelineQueryRequest request)
    {
        var query = _ctx.TimelineEvents.AsNoTracking();
        var id = request.entityId;

        query = (request.entityType, request.includeRelated) switch
        {
            (TimelineEntityTypes.Company, true) => query.Where(x => x.CompanyId == id ||
                (x.SubjectType == TimelineEntityTypes.Company && x.SubjectId == id)),
            (TimelineEntityTypes.Contact, true) => query.Where(x => x.ContactId == id ||
                (x.SubjectType == TimelineEntityTypes.Contact && x.SubjectId == id)),
            (TimelineEntityTypes.Opportunity, true) => query.Where(x => x.OpportunityId == id ||
                (x.SubjectType == TimelineEntityTypes.Opportunity && x.SubjectId == id)),
            (TimelineEntityTypes.Lead, true) => query.Where(x => x.LeadId == id ||
                (x.SubjectType == TimelineEntityTypes.Lead && x.SubjectId == id)),
            _ => query.Where(x => x.SubjectType == request.entityType && x.SubjectId == id)
        };

        if (!string.IsNullOrWhiteSpace(request.eventType))
            query = query.Where(x => x.Type == request.eventType);

        if (!string.IsNullOrWhiteSpace(request.channel))
            query = query.Where(x => x.Channel == request.channel);

        if (request.from is not null)
            query = query.Where(x => x.OccurredAt >= request.from);

        if (request.to is not null)
            query = query.Where(x => x.OccurredAt <= request.to);

        return query;
    }

    private IQueryable<TimelineRow> Project(IQueryable<TimelineEvent> query)
    {
        return from timelineEvent in query
               join user in _ctx.Users.AsNoTracking() on timelineEvent.ActorUserId equals user.Id into actors
               from actor in actors.DefaultIfEmpty()
               select new TimelineRow(
                   timelineEvent.Id,
                   timelineEvent.OccurredAt,
                   timelineEvent.SubjectType,
                   timelineEvent.SubjectId,
                   timelineEvent.Type,
                   timelineEvent.Title,
                   timelineEvent.Summary,
                   timelineEvent.ActorUserId,
                   actor == null ? null : actor.Name,
                   actor == null ? null : actor.Email,
                   timelineEvent.Channel,
                   timelineEvent.AttachmentId,
                   timelineEvent.MetadataJson,
                   timelineEvent.IsSensitive);
    }

    private static TimelineItem Map(TimelineRow row)
    {
        return new TimelineItem(
            row.Id,
            row.OccurredAt,
            row.Type,
            row.Title,
            row.Summary,
            row.ActorUserId,
            row.ActorName,
            row.ActorEmail,
            row.SubjectType,
            row.SubjectId,
            row.Channel,
            row.AttachmentId,
            ParseMetadata(row.MetadataJson),
            row.IsSensitive);
    }

    private static IReadOnlyDictionary<string, string?>? ParseMetadata(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(metadataJson);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string?> { ["raw"] = metadataJson };
        }
    }

    private sealed record TimelineRow(
        Guid Id,
        DateTime OccurredAt,
        string SubjectType,
        Guid SubjectId,
        string Type,
        string Title,
        string? Summary,
        Guid? ActorUserId,
        string? ActorName,
        string? ActorEmail,
        string? Channel,
        Guid? AttachmentId,
        string? MetadataJson,
        bool IsSensitive);
}
