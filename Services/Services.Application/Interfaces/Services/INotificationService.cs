using Services.Application.DTOs;
using Services.Application.DTOs.Notifications;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Services;

public interface INotificationService
{
    Task<PagedResponse<NotificationResponse>> GetAsync(
        Guid userId,
        NotificationQuery query,
        CancellationToken cancellationToken = default);

    Task<NotificationUnreadCountResponse> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationResponse> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<NotificationPreferenceResponse> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationPreferenceResponse> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default);

    Task<NotificationResponse> CreateAsync(
        Guid recipientUserId,
        NotificationType type,
        string title,
        string message,
        Guid? actorUserId = null,
        Guid? teamId = null,
        Guid? projectId = null,
        Guid? taskId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda el mismo aviso para varias personas, con sus correos. Se puede llamar dentro de una
    /// transacción; al confirmarla hay que llamar a <see cref="Deliver"/>.
    /// </summary>
    Task AddAsync(
        IReadOnlyCollection<Guid> recipientUserIds,
        NewNotification content,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Hace llegar lo que guardó <see cref="AddAsync"/>: actualiza la campana de quienes tienen
    /// TaskFlow abierto y empieza a enviar los correos, si hubo.
    /// </summary>
    void Deliver();
}
