using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    string Color,
    Guid? TeamId,
    string? TeamName,
    string Key,
    ProjectStatus Status,
    ProjectTemplate Template,
    Guid? LeadUserId,
    string? LeadName,
    ProjectSettingsResponse Settings,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);
