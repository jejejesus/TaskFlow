using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

public sealed record CreateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset? DueDate,
    Guid? ProjectId,
    TaskCurrentStatus? Status = null,
    Guid? StatusId = null,
    IReadOnlyList<Guid>? AssigneeIds = null);