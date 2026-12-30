using Services.Application.DTOs.CustomFields;
using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <param name="ListId">Lista del proyecto. Sin ella, la tarea queda sin lista.</param>
/// <param name="ParentTaskId">
/// Tarea principal. Sin ella, la tarea no es una subtarea. Con ella, el proyecto y la lista son los
/// suyos y no hace falta enviarlos.
/// </param>
/// <param name="CustomFields">Campos personalizados del proyecto. Los que no se envían conservan su valor.</param>
public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset? DueDate,
    Guid? ProjectId,
    TaskCurrentStatus? Status = null,
    Guid? StatusId = null,
    IReadOnlyList<Guid>? AssigneeIds = null,
    Guid? ListId = null,
    Guid? ParentTaskId = null,
    IReadOnlyList<CustomFieldValueRequest>? CustomFields = null);