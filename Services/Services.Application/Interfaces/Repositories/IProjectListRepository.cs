using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IProjectListRepository
{
    /// <summary>
    /// Ejecuta la acción en una transacción y deja en espera a quien quiera cambiar las listas
    /// del mismo proyecto. Si la acción falla, no se guarda nada.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>Listas del proyecto, por posición.</summary>
    Task<IReadOnlyList<ProjectList>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas y subtareas que tienen esa lista.</summary>
    Task<IReadOnlyList<Guid>> GetTaskIdsAsync(
        Guid listId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ProjectList list,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Elimina la lista. Sus tareas quedan en el proyecto, sin lista.</summary>
    Task DeleteAsync(
        ProjectList list,
        CancellationToken cancellationToken = default);
}
