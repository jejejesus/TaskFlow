using Services.Domain.Entities;

namespace Services.Application.Interfaces.Services;

/// <summary>
/// Avisa de lo que alguien hace en una tarea, menos a esa persona. Los avisos se guardan en la
/// misma transacción que el cambio; al confirmarla hay que llamar a <see cref="SendEmails"/>.
/// </summary>
public interface ITaskNotificationService
{
    /// <summary>No avisa en las tareas personales, porque la asignación es automática.</summary>
    /// <param name="teamId">Equipo de la tarea, o null si es personal.</param>
    Task NotifyAssignedAsync(
        Guid actorUserId,
        TaskItem task,
        Guid? teamId,
        IReadOnlyCollection<Guid> assigneeIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Avisa a quienes siguen la tarea, menos a los mencionados, que ya reciben su propio aviso.
    /// </summary>
    Task NotifyCommentAsync(
        Guid actorUserId,
        TaskItem task,
        Guid? teamId,
        IReadOnlyCollection<Guid> mentionedUserIds,
        CancellationToken cancellationToken = default);

    void SendEmails();
}
