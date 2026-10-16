using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Modules.Notifications.Dtos;
using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications.Interfaces;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> SearchAsync(Guid userId, NotificationListRequest request, CancellationToken ct);
    Task<NotificationDto?> MarkReadAsync(Guid userId, Guid id, CancellationToken ct);
    Task<MarkAllReadResponse> MarkAllReadAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(Guid userId, CancellationToken ct);

    Task<NotificationPreferenceDto> SetPreferenceAsync(
        Guid userId,
        NotificationCategory category,
        bool isEnabled,
        CancellationToken ct);
}
