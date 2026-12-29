using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <param name="Identifier">Por ejemplo, WEB-42. Es null en las tareas sin proyecto.</param>
/// <param name="StartedAt">Cuándo se empezó en realidad. Lo calcula la API.</param>
/// <param name="CompletedAt">Cuándo se terminó. Lo calcula la API.</param>
/// <param name="SubtaskCount">Siempre es 0 en una subtarea.</param>
/// <param name="CompletedSubtaskCount">Subtareas con un estatus del grupo terminado.</param>
/// <param name="OpenBlockerCount">Tareas sin terminar a las que espera esta.</param>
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
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    Guid? ListId,
    string? ListName,
    Guid? ParentTaskId,
    string? ParentTaskTitle,
    int SubtaskCount,
    int CompletedSubtaskCount,
    int OpenBlockerCount,
    Guid CreatedById,
    string? CreatedByName,
    IReadOnlyList<TaskAssigneeResponse> Assignees,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);