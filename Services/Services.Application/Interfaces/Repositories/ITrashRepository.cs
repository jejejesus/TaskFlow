using Services.Application.DTOs.Trash;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

/// <summary>
/// Tareas de la papelera. No incluye las subtareas que se eliminaron junto con su tarea principal.
/// En un equipo, solo las ve quien puede modificar sus tareas; con rol Viewer no aparecen.
/// </summary>
public interface ITrashRepository
{
    /// <summary>Las que la persona puede restaurar, de la más reciente a la más antigua.</summary>
    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedAsync(
        Guid userId,
        TrashQuery query,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Subtareas en la papelera de cada tarea, aunque se hayan eliminado antes que ella. Las tareas
    /// que no tienen no aparecen.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> GetSubtaskCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina definitivamente las que se movieron a la papelera hasta esa fecha. Devuelve cuántas.
    /// </summary>
    Task<int> DeleteOlderThanAsync(
        DateTimeOffset deletedUntil,
        CancellationToken cancellationToken = default);
}
