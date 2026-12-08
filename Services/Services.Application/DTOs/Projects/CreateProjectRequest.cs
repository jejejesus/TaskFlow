using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record CreateProjectRequest(
    string Name,
    string? Description = null,
    string Color = "#6366F1",
    Guid? TeamId = null,
    string? Key = null,
    ProjectTemplate Template = ProjectTemplate.Kanban,
    Guid? LeadUserId = null
);
