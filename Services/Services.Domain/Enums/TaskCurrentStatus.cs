namespace Services.Domain.Enums;

/// <summary>
/// Grupo al que pertenece cada estatus: pendiente, activo o terminado. Los nombres los define
/// cada proyecto.
/// </summary>
public enum TaskCurrentStatus
{
    Todo = 1,
    InProgress = 2,
    Done = 3
}
