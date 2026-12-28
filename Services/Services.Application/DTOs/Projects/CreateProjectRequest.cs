namespace Services.Application.DTOs.Projects;

/// <param name="Key">Sin ella, se usa la que se sugiere a partir del nombre.</param>
public sealed record CreateProjectRequest(
    string Name,
    string? Description = null,
    string Color = "#6366F1",
    Guid? TeamId = null,
    string? Key = null
);