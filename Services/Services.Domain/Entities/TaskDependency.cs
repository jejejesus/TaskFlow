namespace Services.Domain.Entities;

/// <summary>
/// Una tarea espera a que otra termine. Solo une tareas del mismo espacio, así que quien ve una
/// también ve la otra.
/// </summary>
public sealed class TaskDependency
{
    public Guid Id { get; private set; }

    /// <summary>La que debe terminar primero.</summary>
    public Guid BlockingTaskId { get; private set; }

    public TaskItem? BlockingTask { get; private set; }

    /// <summary>La que espera.</summary>
    public Guid BlockedTaskId { get; private set; }

    public TaskItem? BlockedTask { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private TaskDependency()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskDependency Create(TaskItem blocking, TaskItem blocked)
    {
        ArgumentNullException.ThrowIfNull(blocking);
        ArgumentNullException.ThrowIfNull(blocked);

        if (blocking.Id == blocked.Id)
        {
            throw new ArgumentException("Una tarea no puede depender de sí misma.");
        }

        if (blocking.SpaceId != blocked.SpaceId)
        {
            throw new ArgumentException(
                "Solo se pueden relacionar tareas del mismo equipo, o tareas personales entre sí.");
        }

        return new TaskDependency
        {
            Id = Guid.NewGuid(),
            BlockingTaskId = blocking.Id,
            BlockingTask = blocking,
            BlockedTaskId = blocked.Id,
            BlockedTask = blocked,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
