namespace Services.Application.DTOs.Dependencies;

/// <summary>Una dependencia, vista desde una de sus dos tareas.</summary>
public enum TaskDependencyType
{
    /// <summary>La otra tarea debe terminar primero.</summary>
    WaitsFor = 1,

    /// <summary>La otra tarea espera a que esta termine.</summary>
    Blocks = 2
}
