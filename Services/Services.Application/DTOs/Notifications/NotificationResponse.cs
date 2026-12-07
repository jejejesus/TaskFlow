using Services.Domain.Enums;

namespace Services.Application.DTOs.Notifications;

public sealed record NotificationResponse(
    Guid Id,
    NotificationType Type,
    string Title,
    string Message,
    Guid? ActorUserId,
    string? ActorName,
    Guid? TeamId,
    Guid? ProjectId,
    Guid? TaskId,
    bool IsRead,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
