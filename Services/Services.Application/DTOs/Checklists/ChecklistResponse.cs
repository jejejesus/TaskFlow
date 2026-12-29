namespace Services.Application.DTOs.Checklists;

/// <param name="Items">En el orden en que se muestran.</param>
public sealed record ChecklistResponse(
    Guid Id,
    string Name,
    int Position,
    IReadOnlyList<ChecklistItemResponse> Items);

public sealed record ChecklistItemResponse(
    Guid Id,
    string Text,
    bool IsCompleted,
    int Position);

/// <summary>Elementos de todas las listas de una tarea.</summary>
public readonly record struct ChecklistCounts(int Total, int Completed);
