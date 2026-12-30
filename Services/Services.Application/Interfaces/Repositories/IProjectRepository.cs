using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Repositories;

public interface IProjectRepository
{
    /// <summary>
    /// Ejecuta la acción en una transacción, sin que nadie más elija claves en ese espacio mientras
    /// tanto. Si falla, no se guarda nada.
    /// </summary>
    Task<T> RunExclusiveInSpaceAsync<T>(
        Guid spaceId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Claves actuales y anteriores de los proyectos del espacio, y el proyecto de cada una.
    /// </summary>
    Task<IReadOnlyDictionary<string, Guid>> GetKeysAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda el proyecto y reserva su clave.</summary>
    Task AddAsync(
        Project project,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> GetByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task<Project?> GetByIdAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la acción en una transacción que bloquea el proyecto. Espera a quien esté guardando
    /// una de sus tareas, y deja en espera a quien quiera hacerlo.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(
        Guid projectId,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    /// <summary>Sin contar las de la papelera.</summary>
    Task<bool> HasTasksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas del proyecto que aparecen en la papelera.</summary>
    Task<int> CountTasksInTrashAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina definitivamente las tareas del proyecto que están en la papelera.</summary>
    Task DeleteTasksInTrashAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda los cambios y, si la clave es nueva, también la reserva.</summary>
    Task UpdateAsync(
        Project project,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Project project,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<TaskCurrentStatus, int>> GetTaskCountsByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}