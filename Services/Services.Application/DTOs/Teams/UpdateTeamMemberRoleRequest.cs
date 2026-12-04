using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record UpdateTeamMemberRoleRequest(
    TeamRole Role);
