using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Domain.Notifications;

public sealed class NotificationPreference
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public NotificationCategory Category { get; private set; }
    public bool IsEnabled { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; private set; }

    private NotificationPreference() { }

    public static NotificationPreference Create(Guid userId, NotificationCategory category, bool isEnabled)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId invalido.");

        if (!Enum.IsDefined(category))
            throw new DomainException("Category invalida.");

        return new NotificationPreference
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Category = category,
            IsEnabled = isEnabled,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Set(bool isEnabled)
    {
        if (IsEnabled == isEnabled)
            return;

        IsEnabled = isEnabled;
        UpdatedAt = DateTime.UtcNow;
    }
}
