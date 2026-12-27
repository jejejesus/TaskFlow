using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskFollowerRepository
{
    /// <summary>Quienes siguen hoy la tarea, con sus datos.</summary>
    Task<IReadOnlyList<TaskFollower>> GetFollowingAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>También incluye a quienes dejaron de seguir las tareas.</summary>
    Task<IReadOnlyList<TaskFollower>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve quiénes de estas personas son del equipo, y evita que salgan de él hasta que
    /// termine la transacción.
    /// </summary>
    Task<IReadOnlySet<Guid>> LockMembersAsync(
        Guid teamId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda los cambios en los seguidores consultados, además de estos.</summary>
    Task SaveAsync(
        IReadOnlyCollection<TaskFollower> added,
        IReadOnlyCollection<TaskFollower> removed,
        CancellationToken cancellationToken = default);
}
