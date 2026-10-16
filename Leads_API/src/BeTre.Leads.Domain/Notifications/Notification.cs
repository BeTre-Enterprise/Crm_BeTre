using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Notifications;

public sealed class Notification
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string Type { get; private set; } = default!;
    public NotificationCategory Category { get; private set; } = NotificationCategory.Assignment;
    public NotificationSeverity Severity { get; private set; } = NotificationSeverity.Info;
    public string Title { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public string? RelatedEntityType { get; private set; }
    public Guid? RelatedEntityId { get; private set; }

    public string? ActionUrl { get; private set; }

    public string? DedupeKey { get; private set; }

    public string? MetadataJson { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public DateTime? ExpiresAt { get; private set; }

    public bool IsRead => ReadAt is not null;
    public bool IsResolved => ResolvedAt is not null;

    private Notification() { }

    public static Notification Create(
        Guid userId,
        string type,
        NotificationCategory category,
        NotificationSeverity severity,
        string title,
        string message,
        string? relatedEntityType,
        Guid? relatedEntityId,
        string? actionUrl = null,
        string? dedupeKey = null,
        string? metadataJson = null,
        DateTime? expiresAt = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId invalido.");

        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Type e obrigatorio.");

        if (!Enum.IsDefined(category))
            throw new DomainException("Category invalida.");

        if (!Enum.IsDefined(severity))
            throw new DomainException("Severity invalida.");

        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title e obrigatorio.");

        if (string.IsNullOrWhiteSpace(message))
            throw new DomainException("Message e obrigatorio.");

        if (relatedEntityId == Guid.Empty)
            throw new DomainException("RelatedEntityId invalido.");

        return new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type.Trim(),
            Category = category,
            Severity = severity,
            Title = title.Trim(),
            Message = message.Trim(),
            RelatedEntityType = TrimToNull(relatedEntityType),
            RelatedEntityId = relatedEntityId,
            ActionUrl = TrimToNull(actionUrl),
            DedupeKey = TrimToNull(dedupeKey),
            MetadataJson = TrimToNull(metadataJson),
            ExpiresAt = NormalizeUtc(expiresAt),
            CreatedAt = DateTime.UtcNow
        };
    }

    public void MarkRead(DateTime readAtUtc)
    {
        if (ReadAt is null)
            ReadAt = NormalizeUtc(readAtUtc);
    }

    public void Resolve(DateTime resolvedAtUtc)
    {
        if (ResolvedAt is null)
            ResolvedAt = NormalizeUtc(resolvedAtUtc);
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (value is null)
            return null;

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value.Value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }

    private static DateTime NormalizeUtc(DateTime value) => NormalizeUtc((DateTime?)value)!.Value;
}
