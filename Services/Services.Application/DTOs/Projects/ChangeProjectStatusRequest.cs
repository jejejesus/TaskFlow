using Services.Domain.Enums;

namespace Services.Application.DTOs.Projects;

public sealed record ChangeProjectStatusRequest(ProjectLifecycleStatus Status);
