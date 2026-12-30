using Services.Application.DTOs.CustomFields;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Services;

/// <summary>Valores de los campos personalizados en las tareas.</summary>
public interface ITaskCustomFieldService
{
    /// <summary>Valores de cada tarea. Las que no tienen ninguno no aparecen.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<CustomFieldValueResponse>>> GetAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los valores y devuelve lo que cambió en cada tarea. Se llama en la misma transacción
    /// que guarda la tarea, cuando ya está en su proyecto.
    /// </summary>
    Task<ILookup<Guid, TaskFieldChange>> SaveAsync(
        SaveCustomFields change,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Qué valores conservaría la tarea en otro proyecto o, con null, sin proyecto.
    /// </summary>
    Task<TaskMovePreviewResponse> PreviewMoveAsync(
        Guid userId,
        Guid taskId,
        Guid? projectId,
        CancellationToken cancellationToken = default);
}

/// <param name="TeamId">Equipo del proyecto, o null si la tarea es personal.</param>
/// <param name="OwnerId">Dueño de una tarea personal.</param>
/// <param name="Values">Los que se enviaron. Sin ellos, cada campo conserva su valor.</param>
/// <param name="ProjectChanged">La tarea es nueva o cambió de proyecto.</param>
/// <param name="Subtasks">Las que cambiaron de proyecto junto con la tarea.</param>
public sealed record SaveCustomFields(
    TaskItem Task,
    Guid? TeamId,
    Guid OwnerId,
    IReadOnlyList<CustomFieldValueRequest>? Values,
    bool ProjectChanged,
    IReadOnlyList<TaskItem> Subtasks);
