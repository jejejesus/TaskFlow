using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record CreateProjectStatusRequest(
    string Name,
    string Color,
    TaskCurrentStatus Group);
