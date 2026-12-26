namespace Services.Application.DTOs.Projects;

/// <param name="Position">Lugar dentro de su grupo, desde 0. Sin él, no se mueve.</param>
public sealed record UpdateProjectStatusRequest(
    string Name,
    string Color,
    int? Position = null);
