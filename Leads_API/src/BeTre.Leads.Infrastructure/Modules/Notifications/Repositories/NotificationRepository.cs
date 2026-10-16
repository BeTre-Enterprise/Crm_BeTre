using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Notifications;
using BeTre.Leads.Application.Modules.Notifications.Dtos;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Notifications;
using BeTre.Leads.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BeTre.Leads.Infrastructure.Modules.Notifications.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly LeadsDbContext _ctx;

    public NotificationRepository(LeadsDbContext ctx)
    {
        _ctx = ctx;
    }

    public Task AddAsync(Notification notification, CancellationToken ct)
    {
        return _ctx.Notifications.AddAsync(notification, ct).AsTask();
    }

    public async Task<PagedResult<NotificationDto>> SearchAsync(Guid userId, NotificationListRequest request, CancellationToken ct)
    {
        var (page, pageSize) = Pagination.Normalize(request.page, request.pageSize);

        var query = _ctx.Notifications.AsNoTracking()
            .Where(x => x.UserId == userId);

        if (request.isRead is true)
            query = query.Where(x => x.ReadAt != null);
        else if (request.isRead is false)
            query = query.Where(x => x.ReadAt == null);

        if (request.category is not null)
            query = query.Where(x => x.Category == request.category);

        if (request.minSeverity is not null)
            query = query.Where(x => x.Severity >= request.minSeverity);

        if (!request.includeResolved)
            query = query.Where(x => x.ResolvedAt == null);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.ReadAt != null)
            .ThenByDescending(x => x.Severity)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new NotificationDto(
                x.Id,
                x.UserId,
                x.Type,
                x.Category,
                x.Severity,
                x.Title,
                x.Message,
                x.RelatedEntityType,
                x.RelatedEntityId,
                x.ActionUrl,
                x.CreatedAt,
                x.ReadAt,
                x.ReadAt != null,
                x.ResolvedAt,
                x.ResolvedAt != null,
                x.ExpiresAt,
                x.MetadataJson))
            .ToListAsync(ct);

        return new PagedResult<NotificationDto>(items, total, page, pageSize);
    }

    public Task<Notification?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct)
    {
        var query = tracking ? _ctx.Notifications.AsQueryable() : _ctx.Notifications.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<bool> ExistsByDedupeKeyAsync(Guid userId, string dedupeKey, CancellationToken ct)
    {
        return _ctx.Notifications.AnyAsync(x => x.UserId == userId && x.DedupeKey == dedupeKey, ct);
    }

    public async Task<int> MarkAllReadAsync(Guid userId, DateTime readAtUtc, CancellationToken ct)
    {

        var pending = await _ctx.Notifications
            .Where(x => x.UserId == userId && x.ReadAt == null)
            .ToListAsync(ct);

        foreach (var notification in pending)
            notification.MarkRead(readAtUtc);

        return pending.Count;
    }

    public async Task<int> ResolveAsync(
        string relatedEntityType,
        Guid relatedEntityId,
        IReadOnlyCollection<string> types,
        DateTime resolvedAtUtc,
        CancellationToken ct)
    {
        var typeList = types.ToArray();

        var affected = await _ctx.Notifications
            .Where(x => x.RelatedEntityType == relatedEntityType
                && x.RelatedEntityId == relatedEntityId
                && x.ResolvedAt == null
                && typeList.Contains(x.Type))
            .ToListAsync(ct);

        foreach (var notification in affected)
            notification.Resolve(resolvedAtUtc);

        return affected.Count;
    }

    public async Task<bool> IsCategoryEnabledAsync(Guid userId, NotificationCategory category, CancellationToken ct)
    {
        var preference = await _ctx.NotificationPreferences.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Category == category, ct);

        return preference?.IsEnabled ?? NotificationCatalog.IsCategoryEnabledByDefault(category);
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(Guid userId, CancellationToken ct)
    {
        return await _ctx.NotificationPreferences.AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync(ct);
    }

    public Task<NotificationPreference?> GetPreferenceAsync(Guid userId, NotificationCategory category, CancellationToken ct)
    {
        return _ctx.NotificationPreferences
            .SingleOrDefaultAsync(x => x.UserId == userId && x.Category == category, ct);
    }

    public Task AddPreferenceAsync(NotificationPreference preference, CancellationToken ct)
    {
        return _ctx.NotificationPreferences.AddAsync(preference, ct).AsTask();
    }
}
