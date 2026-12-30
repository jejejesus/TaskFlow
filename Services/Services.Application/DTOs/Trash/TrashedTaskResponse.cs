using Services.Domain.Enums;

namespace Services.Application.DTOs.Trash;

/// <param name="ParentIsInTrash">
/// La tarea principal también está en la papelera, así que hay que restaurarla antes.
/// </param>
/// <param name="SubtaskCount">Subtareas en la papelera, que se eliminarían con la tarea.</param>
/// <param name="ExpiresAt">Desde cuándo se borra sola.</param>
public sealed record TrashedTaskResponse(
    Guid Id,
    string? Identifier,
    string Title,
    string StatusName,
    string StatusColor,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    ProjectLifecycleStatus? ProjectStatus,
    Guid? ParentTaskId,
    string? ParentTaskTitle,
    bool ParentIsInTrash,
    int SubtaskCount,
    DateTimeOffset DeletedAt,
    Guid DeletedById,
    string DeletedByName,
    string? DeletedByPhotoUrl,
    DateTimeOffset ExpiresAt);
