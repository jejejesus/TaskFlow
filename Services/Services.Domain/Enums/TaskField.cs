namespace Services.Domain.Enums;

/// <summary>Datos de una tarea que guarda el historial. El número se guarda en la base de datos.</summary>
public enum TaskField
{
    Title = 1,
    Description = 2,
    Status = 3,
    Priority = 4,
    DueDate = 5,
    Project = 6,
    List = 7,
    ParentTask = 8,
    Assignees = 9,

    /// <summary>Tareas a las que espera.</summary>
    WaitsFor = 10,

    /// <summary>Tareas que la esperan.</summary>
    Blocks = 11,

    RelatedTo = 12,

    /// <summary>La original de la que es duplicada.</summary>
    DuplicateOf = 13,

    /// <summary>Sus duplicadas.</summary>
    DuplicatedBy = 14,

    /// <summary>Un campo personalizado del proyecto. El cambio lleva su nombre y su tipo.</summary>
    CustomField = 15
}
