using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record CreateTeamInvitationRequest(
    string Email,
    TeamRole Role = TeamRole.Member);
