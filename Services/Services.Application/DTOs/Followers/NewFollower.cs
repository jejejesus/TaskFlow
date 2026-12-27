using Services.Domain.Enums;

namespace Services.Application.DTOs.Followers;

/// <summary>Persona que debe seguir una tarea por una razón automática.</summary>
public sealed record NewFollower(
    Guid TaskId,
    Guid UserId,
    FollowReasons Reason);
