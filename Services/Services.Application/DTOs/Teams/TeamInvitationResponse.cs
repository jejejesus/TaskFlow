using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record TeamInvitationResponse(
    Guid Id,
    Guid TeamId,
    string TeamName,
    string Email,
    TeamRole Role,
    TeamInvitationStatus Status,
    string? InvitedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
