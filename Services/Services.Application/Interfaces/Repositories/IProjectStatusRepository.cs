using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IProjectStatusRepository
{
    /// <summary>
    /// Ejecuta la acción en una transacción y deja en espera a quien quiera configurar los
    /// estatus del mismo proyecto. Si la acción falla, no se guarda nada.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>Estatus del proyecto, por grupo y posición.</summary>
    Task<IReadOnlyList<ProjectStatus>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> GetTaskCountsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas y subtareas que tienen ese estatus.</summary>
    Task<IReadOnlyList<Guid>> GetTaskIdsAsync(
        Guid statusId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ProjectStatus status,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Pasa las tareas a <paramref name="target"/>, si se indica, y elimina el estatus.</summary>
    Task DeleteAsync(
        ProjectStatus status,
        ProjectStatus? target,
        CancellationToken cancellationToken = default);
}
