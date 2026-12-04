using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record CreateTeamRequest(
    string Name,
    string? Description = null);
