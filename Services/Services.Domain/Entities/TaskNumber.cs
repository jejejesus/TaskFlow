namespace Services.Domain.Entities;

/// <summary>
/// Número que recibió una tarea en un proyecto. Se conserva aunque la tarea cambie de proyecto,
/// para encontrarla con su identificador anterior y devolverle el número si regresa.
/// </summary>
public sealed class TaskNumber
{
    public Guid ProjectId { get; private set; }

    public int Number { get; private set; }

    public Guid TaskId { get; private set; }

    private TaskNumber()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public TaskNumber(Guid projectId, int number, Guid taskId)
    {
        ProjectId = projectId;
        Number = number;
        TaskId = taskId;
    }
}
