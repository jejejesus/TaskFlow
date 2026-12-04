namespace Services.Application.DTOs.Teams;

public sealed record UpdateTeamRequest(
    string Name,
    string? Description = null);
