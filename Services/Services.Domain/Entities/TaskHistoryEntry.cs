using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>Los cambios que una persona hizo en una tarea en una misma edición.</summary>
public sealed class TaskHistoryEntry
{
    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    public Guid UserId { get; private set; }

    public User? User { get; private set; }

    /// <summary>
    /// Equipo de la tarea antes del cambio, o null si era personal. Los nombres de los valores
    /// anteriores son de ese equipo.
    /// </summary>
    public Guid? PreviousTeamId { get; private set; }

    /// <summary>Equipo de la tarea después del cambio, o null si quedó personal.</summary>
    public Guid? TeamId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public ICollection<TaskFieldChange> Changes { get; private set; } =
        new List<TaskFieldChange>();

    private TaskHistoryEntry()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskHistoryEntry Create(
        Guid taskId,
        Guid userId,
        Guid? previousTeamId,
        Guid? teamId,
        IReadOnlyCollection<TaskFieldChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);

        if (taskId == Guid.Empty || userId == Guid.Empty)
        {
            throw new ArgumentException("El identificador es obligatorio.");
        }

        if (changes.Count == 0)
        {
            throw new ArgumentException(
                "Una edición sin cambios no se guarda en el historial.",
                nameof(changes));
        }

        return new TaskHistoryEntry
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            UserId = userId,
            PreviousTeamId = previousTeamId,
            TeamId = teamId,
            CreatedAt = DateTimeOffset.UtcNow,
            Changes = changes.ToList()
        };
    }

    /// <summary>El mismo cambio en varias tareas de un equipo.</summary>
    public static IReadOnlyList<TaskHistoryEntry> CreateForAll(
        IReadOnlyCollection<Guid> taskIds,
        Guid userId,
        Guid? teamId,
        TaskField field,
        string? oldValue,
        string? newValue)
    {
        return taskIds
            .Select(taskId => Create(
                taskId,
                userId,
                teamId,
                teamId,
                [new TaskFieldChange(field, oldValue, newValue)]))
            .ToList();
    }
}
