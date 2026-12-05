using Services.Domain.Enums;

namespace Services.Application.DTOs.Activity;

public sealed record ActivityFeedQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public Guid? TeamId { get; init; }

    public Guid? ProjectId { get; init; }

    public ActivityEventType? Type { get; init; }
}
