using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskLinkRepository
{
    /// <summary>Vínculos de cualquiera de estas tareas, desde ambos extremos y con sus tareas.</summary>
    Task<IReadOnlyList<TaskLink>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tareas y subtareas del mismo espacio que todavía no se vinculan con esta. La búsqueda es por
    /// título o identificador; sin ella, las más recientes.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(
        TaskItem task,
        string? search,
        int limit,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskLink link,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        IReadOnlyCollection<TaskLink> links,
        CancellationToken cancellationToken = default);
}
