namespace Services.Application.DTOs.Projects;

/// <param name="Position">Lugar dentro del proyecto, desde 0. Sin él, no se mueve.</param>
public sealed record UpdateProjectListRequest(string Name, int? Position = null);
