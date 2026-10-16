using BeTre.Leads.Application.Common.Contracts;
using BeTre.Leads.Application.Common.Persistence;
using BeTre.Leads.Application.Modules.Notifications.Dtos;
using BeTre.Leads.Application.Modules.Notifications.Interfaces;
using BeTre.Leads.Domain.Notifications;
using BeTre.Leads.Domain.Shared.Exceptions;

namespace BeTre.Leads.Application.Modules.Notifications;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _repo;
    private readonly IUnitOfWork _uow;

    public NotificationService(INotificationRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public Task<PagedResult<NotificationDto>> SearchAsync(Guid userId, NotificationListRequest request, CancellationToken ct)
    {
        EnsureAuthenticated(userId);
        return _repo.SearchAsync(userId, request, ct);
    }

    public async Task<NotificationDto?> MarkReadAsync(Guid userId, Guid id, CancellationToken ct)
    {
        EnsureAuthenticated(userId);

        var notification = await _repo.GetByIdAsync(id, tracking: true, ct);

        if (notification is null || notification.UserId != userId)
            return null;

        notification.MarkRead(DateTime.UtcNow);
        await _uow.CommitAsync(ct);

        return Map(notification);
    }

    public async Task<MarkAllReadResponse> MarkAllReadAsync(Guid userId, CancellationToken ct)
    {
        EnsureAuthenticated(userId);

        var updated = await _repo.MarkAllReadAsync(userId, DateTime.UtcNow, ct);
        if (updated > 0)
            await _uow.CommitAsync(ct);

        return new MarkAllReadResponse(updated);
    }

    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(Guid userId, CancellationToken ct)
    {
        EnsureAuthenticated(userId);

        var stored = (await _repo.GetPreferencesAsync(userId, ct))
            .ToDictionary(x => x.Category, x => x.IsEnabled);

        return Enum.GetValues<NotificationCategory>()
            .Select(category => new NotificationPreferenceDto(
                category,
                NotificationCatalog.IsMandatoryCategory(category)
                    || (stored.TryGetValue(category, out var enabled)
                        ? enabled
                        : NotificationCatalog.IsCategoryEnabledByDefault(category)),
                NotificationCatalog.IsCategoryEnabledByDefault(category),
                NotificationCatalog.IsMandatoryCategory(category)))
            .ToList();
    }

    public async Task<NotificationPreferenceDto> SetPreferenceAsync(
        Guid userId,
        NotificationCategory category,
        bool isEnabled,
        CancellationToken ct)
    {
        EnsureAuthenticated(userId);

        if (!Enum.IsDefined(category))
            throw new DomainException("Category invalida.");

        if (NotificationCatalog.IsMandatoryCategory(category) && !isEnabled)
        {
            throw new DomainException(
                "Esta categoria não pode ser desativada: ela carrega alertas de segurança da própria conta.");
        }

        var existing = await _repo.GetPreferenceAsync(userId, category, ct);
        if (existing is null)
        {
            await _repo.AddPreferenceAsync(NotificationPreference.Create(userId, category, isEnabled), ct);
        }
        else
        {
            existing.Set(isEnabled);
        }

        await _uow.CommitAsync(ct);

        return new NotificationPreferenceDto(
            category,
            isEnabled,
            NotificationCatalog.IsCategoryEnabledByDefault(category),
            NotificationCatalog.IsMandatoryCategory(category));
    }

    private static void EnsureAuthenticated(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
    }

    private static NotificationDto Map(Notification notification)
    {
        return new NotificationDto(
            notification.Id,
            notification.UserId,
            notification.Type,
            notification.Category,
            notification.Severity,
            notification.Title,
            notification.Message,
            notification.RelatedEntityType,
            notification.RelatedEntityId,
            notification.ActionUrl,
            notification.CreatedAt,
            notification.ReadAt,
            notification.IsRead,
            notification.ResolvedAt,
            notification.IsResolved,
            notification.ExpiresAt,
            notification.MetadataJson);
    }
}
