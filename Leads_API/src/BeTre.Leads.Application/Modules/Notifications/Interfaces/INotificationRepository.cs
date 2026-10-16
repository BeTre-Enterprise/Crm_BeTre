using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Notifications.Dtos;
using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications.Interfaces;

public interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken ct);
    Task<PagedResult<NotificationDto>> SearchAsync(Guid userId, NotificationListRequest request, CancellationToken ct);
    Task<Notification?> GetByIdAsync(Guid id, bool tracking, CancellationToken ct);

    Task<bool> ExistsByDedupeKeyAsync(Guid userId, string dedupeKey, CancellationToken ct);

    Task<int> MarkAllReadAsync(Guid userId, DateTime readAtUtc, CancellationToken ct);

    Task<int> ResolveAsync(
        string relatedEntityType,
        Guid relatedEntityId,
        IReadOnlyCollection<string> types,
        DateTime resolvedAtUtc,
        CancellationToken ct);

    Task<bool> IsCategoryEnabledAsync(Guid userId, NotificationCategory category, CancellationToken ct);

    Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(Guid userId, CancellationToken ct);
    Task<NotificationPreference?> GetPreferenceAsync(Guid userId, NotificationCategory category, CancellationToken ct);
    Task AddPreferenceAsync(NotificationPreference preference, CancellationToken ct);
}
