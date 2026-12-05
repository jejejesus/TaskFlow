using Services.Domain.Enums;

namespace Services.Application.DTOs.Notifications;

public sealed record NotificationQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public bool? IsRead { get; init; }

    public NotificationType? Type { get; init; }
}
