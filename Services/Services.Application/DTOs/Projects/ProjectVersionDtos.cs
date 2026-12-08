using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record CreateProjectVersionRequest(
    string Name,
    string? Description = null,
    DateTimeOffset? ReleaseDate = null);

public sealed record UpdateProjectVersionRequest(
    string Name,
    string? Description = null,
    DateTimeOffset? ReleaseDate = null);

public sealed record ReleaseProjectVersionRequest(
    DateTimeOffset? ReleaseDate = null);

public sealed record ProjectVersionResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    string? Description,
    DateTimeOffset? ReleaseDate,
    ProjectVersionStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
