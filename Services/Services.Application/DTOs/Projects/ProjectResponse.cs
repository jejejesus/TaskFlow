namespace Services.Application.DTOs.Projects;

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string Key,
    string? Description,
    string Color,
    Guid? TeamId,
    string? TeamName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);