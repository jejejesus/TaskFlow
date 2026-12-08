using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record UpdateProjectStatusRequest(ProjectStatus Status);

public sealed record AssignProjectLeadRequest(Guid LeadUserId);
