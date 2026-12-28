namespace Services.Domain.Entities;

/// <summary>
/// Último número entregado a las tareas de un proyecto. Está fuera de Projects porque guardar una
/// tarea bloquea su proyecto, y dos personas a la vez se esperarían entre sí.
/// </summary>
public sealed class ProjectTaskCounter
{
    public Guid ProjectId { get; private set; }

    public int LastNumber { get; private set; }

    private ProjectTaskCounter()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public ProjectTaskCounter(Guid projectId)
    {
        ProjectId = projectId;
    }
}
