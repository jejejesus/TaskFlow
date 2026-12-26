using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record ProjectStatusResponse(
    Guid Id,
    string Name,
    string Color,
    TaskCurrentStatus Group,
    int Position,
    int TaskCount);
