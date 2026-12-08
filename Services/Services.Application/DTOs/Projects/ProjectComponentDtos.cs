namespace Services.Application.DTOs.Projects;

public sealed record CreateProjectComponentRequest(
    string Name,
    string? Description = null,
    Guid? LeadUserId = null);

public sealed record UpdateProjectComponentRequest(
    string Name,
    string? Description = null,
    Guid? LeadUserId = null);

public sealed record ProjectComponentResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    string? Description,
    Guid? LeadUserId,
    string? LeadName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
