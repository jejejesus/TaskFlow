using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record TeamMemberResponse(
    Guid UserId,
    string? FullName,
    string Email,
    string? ProfilePhotoUrl,
    TeamRole Role,
    DateTimeOffset JoinedAt);
