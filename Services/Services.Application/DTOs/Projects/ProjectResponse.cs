using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string Key,
    string? Description,
    string Color,
    ProjectLifecycleStatus Status,
    Guid? TeamId,
    string? TeamName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);