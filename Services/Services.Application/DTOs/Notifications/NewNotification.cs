using Services.Domain.Enums;

namespace Services.Application.DTOs.Notifications;

/// <summary>Contenido de un aviso, igual para todas las personas que lo reciben.</summary>
public sealed record NewNotification(
    NotificationType Type,
    string Title,
    string Message,
    Guid? ActorUserId = null,
    Guid? TeamId = null,
    Guid? ProjectId = null,
    Guid? TaskId = null);
