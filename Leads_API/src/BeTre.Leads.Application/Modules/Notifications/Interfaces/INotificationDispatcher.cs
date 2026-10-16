using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications.Interfaces;

public sealed record NotificationDispatchRequest(
    Guid UserId,
    string Type,
    string Title,
    string Message,
    Guid RelatedEntityId,

    string? Discriminator = null,

    string? MetadataJson = null,

    DateTime? OccurredAtUtc = null);

public interface INotificationDispatcher
{

    Task<Notification?> DispatchAsync(NotificationDispatchRequest request, CancellationToken ct);

    Task<int> ResolveAsync(
        string relatedEntityType,
        Guid relatedEntityId,
        IReadOnlyCollection<string> types,
        CancellationToken ct);
}
