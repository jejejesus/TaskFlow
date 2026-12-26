using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <param name="ListId">Lista del proyecto. Sin ella, la tarea queda sin lista.</param>
public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset? DueDate,
    Guid? ProjectId,
    TaskCurrentStatus? Status = null,
    Guid? StatusId = null,
    IReadOnlyList<Guid>? AssigneeIds = null,
    Guid? ListId = null);