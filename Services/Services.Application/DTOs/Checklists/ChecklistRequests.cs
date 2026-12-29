namespace Services.Application.DTOs.Checklists;

public sealed record CreateChecklistRequest(string Name);

/// <param name="Position">Lugar entre las listas de la tarea. Sin él, no se mueve.</param>
public sealed record UpdateChecklistRequest(string Name, int? Position = null);

public sealed record AddChecklistItemRequest(string Text);

/// <summary>
/// Solo cambia lo que se envía, para que marcar un elemento no deshaga lo que otra persona escribió
/// mientras tanto.
/// </summary>
public sealed record UpdateChecklistItemRequest(
    string? Text = null,
    bool? IsCompleted = null,
    int? Position = null);
