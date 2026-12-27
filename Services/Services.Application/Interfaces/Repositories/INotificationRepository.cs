using Services.Application.DTOs.Notifications;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface INotificationRepository
{
    /// <summary>Guarda la notificación y su correo, si lo hay: los dos o ninguno.</summary>
    Task AddAsync(
        Notification notification,
        PendingEmail? email,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda todas las notificaciones y sus correos, o nada.</summary>
    Task AddRangeAsync(
        IReadOnlyCollection<Notification> notifications,
        IReadOnlyCollection<PendingEmail> emails,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId,
        NotificationQuery query,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Notification notification,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Notification notification,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default);

    Task<NotificationPreference?> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Solo incluye a quienes han guardado sus preferencias.</summary>
    Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task AddPreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default);

    Task UpdatePreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default);
}
