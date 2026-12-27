using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs;
using Services.Application.DTOs.Notifications;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class NotificationService(
    INotificationRepository notificationRepository,
    IUserRepository userRepository,
    IEmailQueue emailQueue
) : INotificationService
{
    public async Task<PagedResponse<NotificationResponse>> GetAsync(
        Guid userId,
        NotificationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateUserId(userId);

        ValidateQuery(query);

        var (items, totalCount) =
            await notificationRepository.GetPagedByUserIdAsync(
                userId,
                query,
                cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)query.PageSize);

        return new PagedResponse<NotificationResponse>(
            Items: items.Select(MapToResponse).ToList(),
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    public async Task<NotificationUnreadCountResponse> GetUnreadCountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var count = await notificationRepository.CountUnreadAsync(
            userId,
            cancellationToken);

        return new NotificationUnreadCountResponse(count);
    }

    public async Task<NotificationResponse> MarkAsReadAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateNotificationId(notificationId);

        var notification = await notificationRepository.GetByIdAsync(
            notificationId,
            userId,
            cancellationToken)
            ?? throw new NotFoundException("La notificación no existe.");

        if (notification.MarkAsRead())
        {
            await notificationRepository.UpdateAsync(
                notification,
                cancellationToken);
        }

        return MapToResponse(notification);
    }

    public async Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        await notificationRepository.MarkAllAsReadAsync(
            userId,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateNotificationId(notificationId);

        var notification = await notificationRepository.GetByIdAsync(
            notificationId,
            userId,
            cancellationToken)
            ?? throw new NotFoundException("La notificación no existe.");

        await notificationRepository.DeleteAsync(
            notification,
            cancellationToken);
    }

    public async Task<NotificationPreferenceResponse> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var preferences = await notificationRepository.GetPreferencesAsync(
            userId,
            cancellationToken)
            ?? NotificationPreference.CreateDefault(userId);

        return MapToResponse(preferences);
    }

    public async Task<NotificationPreferenceResponse> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserId(userId);

        var preferences = await notificationRepository.GetPreferencesAsync(
            userId,
            cancellationToken);

        if (preferences is null)
        {
            preferences = NotificationPreference.CreateDefault(userId);

            preferences.Update(
                request.EmailEnabled,
                request.EmailForMentions,
                request.EmailForInvitations,
                request.EmailForTeamActivity);

            await notificationRepository.AddPreferencesAsync(
                preferences,
                cancellationToken);
        }
        else
        {
            preferences.Update(
                request.EmailEnabled,
                request.EmailForMentions,
                request.EmailForInvitations,
                request.EmailForTeamActivity);

            await notificationRepository.UpdatePreferencesAsync(
                preferences,
                cancellationToken);
        }

        return MapToResponse(preferences);
    }

    public async Task<NotificationResponse> CreateAsync(
        Guid recipientUserId,
        NotificationType type,
        string title,
        string message,
        Guid? actorUserId = null,
        Guid? teamId = null,
        Guid? projectId = null,
        Guid? taskId = null,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(recipientUserId);

        var recipient = await userRepository.GetByIdAsync(
            recipientUserId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        var notification = Notification.Create(
            userId: recipientUserId,
            type: type,
            title: title,
            message: message,
            actorUserId: actorUserId,
            teamId: teamId,
            projectId: projectId,
            taskId: taskId);

        // El correo se envía después, en segundo plano, para no hacer esperar a la petición.
        var email = await ShouldSendEmailAsync(
                recipientUserId,
                type,
                cancellationToken)
            ? PendingEmail.Create(
                recipient.Email.Value,
                notification.Title,
                notification.Message,
                notification.CreatedAt)
            : null;

        await notificationRepository.AddAsync(
            notification,
            email,
            cancellationToken);

        if (email is not null)
        {
            emailQueue.NotifyAdded();
        }

        if (actorUserId.HasValue)
        {
            notification = await notificationRepository.GetByIdAsync(
                notification.Id,
                recipientUserId,
                cancellationToken)
                ?? notification;
        }

        return MapToResponse(notification);
    }

    private async Task<bool> ShouldSendEmailAsync(
        Guid userId,
        NotificationType type,
        CancellationToken cancellationToken)
    {
        if (!emailQueue.IsEnabled)
        {
            return false;
        }

        var preferences = await notificationRepository.GetPreferencesAsync(
            userId,
            cancellationToken)
            ?? NotificationPreference.CreateDefault(userId);

        if (!preferences.EmailEnabled)
        {
            return false;
        }

        return type switch
        {
            NotificationType.Mention => preferences.EmailForMentions,
            NotificationType.TeamInvitation => preferences.EmailForInvitations,
            NotificationType.TeamActivity => preferences.EmailForTeamActivity,
            _ => true
        };
    }

    private static void ValidateQuery(NotificationQuery query)
    {
        if (query.Page < 1)
        {
            throw new ValidationException(
                "La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ValidationException(
                "El tamaño de página debe estar entre 1 y 100.");
        }

        if (query.Type.HasValue && !Enum.IsDefined(query.Type.Value))
        {
            throw new ValidationException(
                "El tipo de notificación no es válido.");
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }
    }

    private static void ValidateNotificationId(Guid notificationId)
    {
        if (notificationId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la notificación no es válido.");
        }
    }

    private static NotificationResponse MapToResponse(
        Notification notification)
    {
        var actor = notification.Actor;

        return new NotificationResponse(
            Id: notification.Id,
            Type: notification.Type,
            Title: notification.Title,
            Message: notification.Message,
            ActorUserId: notification.ActorUserId,
            ActorName: actor?.FullName?.FullName ?? actor?.Email.Value,
            TeamId: notification.TeamId,
            ProjectId: notification.ProjectId,
            TaskId: notification.TaskId,
            IsRead: notification.IsRead,
            CreatedAt: notification.CreatedAt,
            ReadAt: notification.ReadAt);
    }

    private static NotificationPreferenceResponse MapToResponse(
        NotificationPreference preferences)
    {
        return new NotificationPreferenceResponse(
            UserId: preferences.UserId,
            EmailEnabled: preferences.EmailEnabled,
            EmailForMentions: preferences.EmailForMentions,
            EmailForInvitations: preferences.EmailForInvitations,
            EmailForTeamActivity: preferences.EmailForTeamActivity,
            UpdatedAt: preferences.UpdatedAt);
    }
}
