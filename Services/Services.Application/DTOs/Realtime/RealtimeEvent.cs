namespace Services.Application.DTOs.Realtime;

/// <summary>
/// Dice qué cambió, sin su contenido. Quien lo recibe vuelve a pedir los datos, y así la API
/// revisa sus permisos.
/// </summary>
public sealed record RealtimeEvent(
    RealtimeEventType Type,
    Guid? TaskId = null,
    Guid? ParentTaskId = null,
    Guid? ProjectId = null);
