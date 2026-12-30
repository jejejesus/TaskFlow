using Services.Domain.Enums;

namespace Services.Application.DTOs.CustomFields;

/// <param name="Value">
/// Según el tipo: texto, número, fecha AAAA-MM-DD, identificador de la opción o de la persona,
/// true, o un enlace.
/// </param>
/// <param name="Label">Nombre de la opción o de la persona. Es null en los demás tipos.</param>
public sealed record CustomFieldValueResponse(
    Guid FieldId,
    string Name,
    CustomFieldType Type,
    object Value,
    string? Label);

/// <summary>Qué pasa con los campos personalizados de una tarea al moverla de proyecto.</summary>
/// <param name="CustomFields">Los que conserva, con los campos del proyecto nuevo.</param>
/// <param name="LostFields">Los que se pierden, también en sus subtareas.</param>
public sealed record TaskMovePreviewResponse(
    IReadOnlyList<CustomFieldValueResponse> CustomFields,
    IReadOnlyList<LostCustomFieldResponse> LostFields);

/// <param name="Value">El valor que pierde la tarea, o null si solo lo pierden sus subtareas.</param>
/// <param name="SubtaskCount">Subtareas que pierden su valor en este campo.</param>
public sealed record LostCustomFieldResponse(
    string Name,
    CustomFieldValueResponse? Value,
    int SubtaskCount);
