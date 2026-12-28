using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <param name="Identifier">Por ejemplo, WEB-42. Es null en las tareas sin proyecto.</param>
/// <param name="SubtaskCount">Siempre es 0 en una subtarea.</param>
/// <param name="CompletedSubtaskCount">Subtareas con un estatus del grupo terminado.</param>
public sealed record TaskResponse(
    Guid Id,
    string? Identifier,
    string Title,
    string? Description,
    TaskCurrentStatus Status,
    Guid? StatusId,
    string StatusName,
    string StatusColor,
    TaskPriority Priority,
    DateTimeOffset? DueDate,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    Guid? ListId,
    string? ListName,
    Guid? ParentTaskId,
    string? ParentTaskTitle,
    int SubtaskCount,
    int CompletedSubtaskCount,
    Guid CreatedById,
    string? CreatedByName,
    IReadOnlyList<TaskAssigneeResponse> Assignees,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);