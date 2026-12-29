using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Une dos tareas que tratan de lo mismo. Como las dependencias, solo une tareas del mismo
/// espacio, así que quien ve una también ve la otra.
/// </summary>
public sealed class TaskLink
{
    public Guid Id { get; private set; }

    public TaskLinkKind Kind { get; private set; }

    /// <summary>Si es una duplicada, la que repite a la otra. Si no, el orden no significa nada.</summary>
    public Guid TaskId { get; private set; }

    public TaskItem? Task { get; private set; }

    /// <summary>Si es una duplicada, la original.</summary>
    public Guid OtherTaskId { get; private set; }

    public TaskItem? OtherTask { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private TaskLink()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskLink Create(TaskLinkKind kind, TaskItem task, TaskItem other)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(other);

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "El tipo de vínculo no es válido.");
        }

        if (task.Id == other.Id)
        {
            throw new ArgumentException("Una tarea no se puede vincular consigo misma.");
        }

        if (task.SpaceId != other.SpaceId)
        {
            throw new ArgumentException(
                "Solo se pueden vincular tareas del mismo equipo, o tareas personales entre sí.");
        }

        return new TaskLink
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            TaskId = task.Id,
            Task = task,
            OtherTaskId = other.Id,
            OtherTask = other,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    /// <summary>La tarea del otro extremo.</summary>
    public TaskItem GetOther(Guid taskId)
    {
        return taskId == TaskId ? OtherTask! : Task!;
    }

    /// <summary>Con qué campo aparece el vínculo en el historial de esa tarea.</summary>
    public TaskField GetField(Guid taskId)
    {
        return Kind == TaskLinkKind.Related
            ? TaskField.RelatedTo
            : taskId == TaskId ? TaskField.DuplicateOf : TaskField.DuplicatedBy;
    }
}
