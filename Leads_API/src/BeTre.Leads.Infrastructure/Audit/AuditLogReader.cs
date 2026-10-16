using BeTre.Leads.Application.Audit.Contracts;
using BeTre.Leads.Application.Audit.Dtos;
using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Domain.Audit;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Audit;

internal sealed class AuditLogReader : IAuditLogReader
{
    private readonly LeadsDbContext _db;

    public AuditLogReader(LeadsDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<AuditLogDto>> SearchAsync(AuditLogQueryRequest request, CancellationToken ct)
    {
        var page = request.page < 1 ? 1 : request.page;
        var pageSize = request.pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => request.pageSize
        };

        var query = _db.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.entityType))
            query = query.Where(x => x.EntityType == request.entityType);

        if (!string.IsNullOrWhiteSpace(request.entityId))
            query = query.Where(x => x.EntityId == request.entityId);

        if (request.actorUserId.HasValue)
            query = query.Where(x => x.ActorUserId == request.actorUserId.Value);

        if (request.from.HasValue)
            query = query.Where(x => x.OccurredAt >= request.from.Value);

        if (request.to.HasValue)
            query = query.Where(x => x.OccurredAt <= request.to.Value);

        if (!string.IsNullOrWhiteSpace(request.action))
            query = query.Where(x => x.Action == request.action);

        var total = await query.CountAsync(ct);

        query = ApplySort(query, request.sortBy, request.sortDir);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AuditLogDto(
                x.Id,
                x.OccurredAt,
                x.ActorUserId,
                x.ActorEmail,
                x.Action,
                x.EntityType,
                x.EntityId,
                x.RequestId,
                x.TraceId,
                x.Ip,
                x.UserAgent,
                x.OldValuesJson,
                x.NewValuesJson,
                x.MetadataJson))
            .ToArrayAsync(ct);

        return new PagedResult<AuditLogDto>(items, total, page, pageSize);
    }

    public Task<AuditLogDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return _db.AuditLogs
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new AuditLogDto(
                x.Id,
                x.OccurredAt,
                x.ActorUserId,
                x.ActorEmail,
                x.Action,
                x.EntityType,
                x.EntityId,
                x.RequestId,
                x.TraceId,
                x.Ip,
                x.UserAgent,
                x.OldValuesJson,
                x.NewValuesJson,
                x.MetadataJson))
            .SingleOrDefaultAsync(ct);
    }

    private static IQueryable<AuditLog> ApplySort(IQueryable<AuditLog> query, string? sortBy, string? sortDir)
    {
        var asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.ToLowerInvariant() switch
        {
            "action" => asc ? query.OrderBy(x => x.Action) : query.OrderByDescending(x => x.Action),
            "entitytype" => asc ? query.OrderBy(x => x.EntityType) : query.OrderByDescending(x => x.EntityType),
            "actoremail" => asc ? query.OrderBy(x => x.ActorEmail) : query.OrderByDescending(x => x.ActorEmail),
            "occurredat" => asc ? query.OrderBy(x => x.OccurredAt) : query.OrderByDescending(x => x.OccurredAt),
            _ => query.OrderByDescending(x => x.OccurredAt)
        };
    }
}
