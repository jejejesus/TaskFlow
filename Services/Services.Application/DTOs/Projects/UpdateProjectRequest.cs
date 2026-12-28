namespace Services.Application.DTOs.Projects;

/// <param name="Key">Sin ella, se conserva la actual.</param>
public sealed record UpdateProjectRequest(
    string Name,
    string? Description = null,
    string Color = "#6366F1",
    string? Key = null
);