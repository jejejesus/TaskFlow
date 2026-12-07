using Services.Domain.Enums;

namespace Services.Application.DTOs.Activity;

public sealed record ActivityEventResponse(
    Guid Id,
    ActivityEventType Type,
    string Message,
    Guid ActorUserId,
    string? ActorName,
    Guid? TeamId,
    string? TeamName,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    Guid? TaskId,
    string? Metadata,
    DateTimeOffset CreatedAt);
