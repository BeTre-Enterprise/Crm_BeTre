using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications.Dtos;

public sealed record NotificationListRequest(
    int page = 1,
    int pageSize = 20,
    bool? isRead = null,
    NotificationCategory? category = null,
    NotificationSeverity? minSeverity = null,

    bool includeResolved = false);

public sealed record NotificationDto(
    Guid Id,
    Guid UserId,
    string Type,
    NotificationCategory Category,
    NotificationSeverity Severity,
    string Title,
    string Message,
    string? RelatedEntityType,
    Guid? RelatedEntityId,
    string? ActionUrl,
    DateTime CreatedAt,
    DateTime? ReadAt,
    bool IsRead,
    DateTime? ResolvedAt,
    bool IsResolved,
    DateTime? ExpiresAt,
    string? MetadataJson);

public sealed record NotificationPreferenceDto(
    NotificationCategory Category,
    bool IsEnabled,

    bool IsEnabledByDefault,

    bool IsMandatory);

public sealed record NotificationPreferenceUpdateRequest(bool isEnabled);

public sealed record MarkAllReadResponse(int Updated);
