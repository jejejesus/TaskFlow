using Services.Domain.Enums;

namespace Services.Application.DTOs.Dependencies;

/// <param name="Type">Qué hace la tarea consultada con <paramref name="Task"/>.</param>
public sealed record TaskDependencyResponse(
    Guid Id,
    TaskDependencyType Type,
    RelatedTaskResponse Task);

/// <summary>Los datos de una tarea que hacen falta para reconocerla.</summary>
public sealed record RelatedTaskResponse(
    Guid Id,
    string? Identifier,
    string Title,
    TaskCurrentStatus Status,
    string StatusName,
    string StatusColor,
    string? ProjectName,
    string? ProjectColor,
    string? ParentTaskTitle);

/// <param name="TaskId">La otra tarea.</param>
public sealed record AddTaskDependencyRequest(
    TaskDependencyType Type,
    Guid TaskId);
