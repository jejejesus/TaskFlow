namespace Services.Application.Interfaces.Services;

public interface IDueReminderService
{
    /// <summary>Tareas con algún aviso de fecha límite pendiente en este momento.</summary>
    Task<IReadOnlyList<Guid>> GetPendingTaskIdsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Envía los avisos pendientes de una tarea y los anota, todos o ninguno. Vuelve a revisar la
    /// tarea, por si cambió. Devuelve cuántos envió.
    /// </summary>
    Task<int> SendAsync(Guid taskId, CancellationToken cancellationToken = default);
}
