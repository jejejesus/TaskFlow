using Services.Domain.Enums;

namespace Services.Application.DTOs.Activity;

public sealed record ActivityEventRequest(
    Guid ActorUserId,
    ActivityEventType Type,
    string Message,
    Guid? TeamId = null,
    Guid? ProjectId = null,
    Guid? TaskId = null,
    string? Metadata = null);
