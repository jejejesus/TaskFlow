using Services.Application.DTOs.DueReminders;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IDueReminderRepository
{
    /// <summary>
    /// Responsables de las tareas sin terminar que vencen entre las dos fechas. Con
    /// <paramref name="taskId"/>, solo los de esa tarea.
    /// </summary>
    Task<IReadOnlyList<DueReminderCandidate>> GetCandidatesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        Guid? taskId = null,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(
        IReadOnlyCollection<TaskDueReminder> reminders,
        CancellationToken cancellationToken = default);
}
