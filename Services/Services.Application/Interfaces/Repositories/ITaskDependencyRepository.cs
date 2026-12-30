using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskDependencyRepository
{
    /// <summary>
    /// Deja en espera a quien quiera agregar otra dependencia en el mismo espacio, hasta terminar
    /// la transacción. Sin esto, dos personas podrían formar un ciclo entre las dos.
    /// </summary>
    Task LockSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Dependencias de cualquiera de estas tareas, en ambos sentidos y con sus tareas. Con
    /// includeTrash, también las que tienen una tarea en la papelera.
    /// </summary>
    Task<IReadOnlyList<TaskDependency>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        bool includeTrash = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tareas sin terminar que bloquean a cada una. Las que no están bloqueadas no aparecen.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> GetOpenBlockerCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// El camino más corto en el que cada tarea bloquea a la siguiente, con ambos extremos, o una
    /// lista vacía si no hay ninguno. Puede pasar por tareas de la papelera.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> FindPathAsync(
        Guid fromTaskId,
        Guid toTaskId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tareas y subtareas del mismo espacio que todavía no se relacionan con esta. La búsqueda es
    /// por título o identificador; sin ella, las más recientes.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(
        TaskItem task,
        string? search,
        int limit,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskDependency dependency,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        IReadOnlyCollection<TaskDependency> dependencies,
        CancellationToken cancellationToken = default);
}
