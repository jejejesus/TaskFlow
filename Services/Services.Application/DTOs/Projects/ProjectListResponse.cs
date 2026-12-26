namespace Services.Application.DTOs.Projects;

public sealed record ProjectListResponse(
    Guid Id,
    string Name,
    int Position,
    int TaskCount);
