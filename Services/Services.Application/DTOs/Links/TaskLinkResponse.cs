using Services.Application.DTOs.Dependencies;

namespace Services.Application.DTOs.Links;

/// <param name="Type">Qué es la tarea consultada respecto a <paramref name="Task"/>.</param>
public sealed record TaskLinkResponse(
    Guid Id,
    TaskLinkType Type,
    RelatedTaskResponse Task);

/// <param name="TaskId">La otra tarea.</param>
public sealed record AddTaskLinkRequest(
    TaskLinkType Type,
    Guid TaskId);
