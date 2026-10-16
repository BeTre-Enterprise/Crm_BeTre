using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Notifications;

namespace BeTre.Leads.Application.Modules.Notifications;

public sealed class NotificationDispatcher : INotificationDispatcher
{
    private readonly INotificationRepository _repository;

    public NotificationDispatcher(INotificationRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<Notification?> DispatchAsync(NotificationDispatchRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId == Guid.Empty || request.RelatedEntityId == Guid.Empty)
            return null;

        var definition = NotificationCatalog.Get(request.Type);

        if (!definition.IsMandatory
            && !await _repository.IsCategoryEnabledAsync(request.UserId, definition.Category, ct))
        {
            return null;
        }

        var occurredAt = Normalize(request.OccurredAtUtc ?? DateTime.UtcNow);
        var dedupeKey = BuildDedupeKey(definition, request, occurredAt);

        if (await _repository.ExistsByDedupeKeyAsync(request.UserId, dedupeKey, ct))
            return null;

        var notification = Notification.Create(
            request.UserId,
            definition.Type,
            definition.Category,
            definition.Severity,
            request.Title,
            request.Message,
            definition.RelatedEntityType,
            request.RelatedEntityId,
            NotificationTargets.Build(definition.RelatedEntityType, request.RelatedEntityId),
            dedupeKey,
            request.MetadataJson,
            definition.Retention is { } retention ? occurredAt.Add(retention) : null);

        await _repository.AddAsync(notification, ct);
        return notification;
    }

    public Task<int> ResolveAsync(
        string relatedEntityType,
        Guid relatedEntityId,
        IReadOnlyCollection<string> types,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(types);

        if (string.IsNullOrWhiteSpace(relatedEntityType) || relatedEntityId == Guid.Empty || types.Count == 0)
            return Task.FromResult(0);

        return _repository.ResolveAsync(relatedEntityType, relatedEntityId, types, DateTime.UtcNow, ct);
    }

    internal static string BuildDedupeKey(
        NotificationEventDefinition definition,
        NotificationDispatchRequest request,
        DateTime occurredAtUtc)
    {
        var discriminator = string.IsNullOrWhiteSpace(request.Discriminator)
            ? string.Empty
            : $":{request.Discriminator.Trim()}";

        var head = $"{definition.Type}:{request.RelatedEntityId}{discriminator}";

        if (definition.DedupeWindow <= TimeSpan.Zero)
            return head;

        var bucket = occurredAtUtc.Ticks / definition.DedupeWindow.Ticks;
        return $"{head}:{bucket}";
    }

    private static DateTime Normalize(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
