using Services.Domain.Enums;

namespace Services.Application.DTOs.CustomFields;

/// <param name="TaskCount">Tareas y subtareas que tienen valor en este campo.</param>
/// <param name="Options">En orden. Está vacía si el campo no es una lista.</param>
public sealed record CustomFieldResponse(
    Guid Id,
    string Name,
    CustomFieldType Type,
    bool IsRequired,
    int Position,
    int TaskCount,
    IReadOnlyList<CustomFieldOptionResponse> Options);

/// <param name="TaskCount">Tareas y subtareas que tienen esta opción.</param>
public sealed record CustomFieldOptionResponse(
    Guid Id,
    string Name,
    int TaskCount);
