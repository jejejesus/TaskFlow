namespace Services.Application.DTOs.Followers;

/// <summary>
/// <paramref name="IsFollowing"/> indica si la sigue quien pregunta.
/// </summary>
public sealed record TaskFollowersResponse(
    bool IsFollowing,
    IReadOnlyList<TaskFollowerResponse> Followers);
