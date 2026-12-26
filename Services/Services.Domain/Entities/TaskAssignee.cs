namespace Services.Domain.Entities;

/// <summary>Persona responsable de una tarea.</summary>
public sealed class TaskAssignee
{
    public Guid TaskId { get; private set; }

    public Guid UserId { get; private set; }

    public User? User { get; private set; }

    public DateTimeOffset AssignedAt { get; private set; }

    private TaskAssignee()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    internal TaskAssignee(Guid taskId, Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del responsable es obligatorio.",
                nameof(userId));
        }

        TaskId = taskId;
        UserId = userId;
        AssignedAt = DateTimeOffset.UtcNow;
    }
}
