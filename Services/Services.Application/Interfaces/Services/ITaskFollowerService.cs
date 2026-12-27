using Services.Application.DTOs.Followers;

namespace Services.Application.Interfaces.Services;

public interface ITaskFollowerService
{
    Task<TaskFollowersResponse> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Sigue la tarea o, con <paramref name="isFollowing"/> false, la deja de seguir.</summary>
    Task<TaskFollowersResponse> SetFollowingAsync(
        Guid userId,
        Guid taskId,
        bool isFollowing,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega seguidores de forma automática. Omite a quien ya se le aplicó la misma razón o ya no
    /// es del equipo. Se debe llamar dentro de ITaskRepository.RunExclusiveAsync, con las tareas
    /// ya guardadas. Devuelve si alguien empezó a seguir una tarea.
    /// </summary>
    /// <param name="teamId">Equipo de las tareas, o null si son personales.</param>
    Task<bool> AddAsync(
        Guid? teamId,
        IReadOnlyCollection<NewFollower> followers,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Quita a quienes ya no tienen acceso después de mover las tareas a otro equipo o, con
    /// <paramref name="teamId"/> null, a un espacio personal. Se debe llamar dentro de
    /// ITaskRepository.RunExclusiveAsync.
    /// </summary>
    Task RemoveWithoutAccessAsync(
        IReadOnlyCollection<Guid> taskIds,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken = default);
}
