using Services.Domain.Enums;

namespace Services.Application.DTOs.History;

/// <summary><c>Cursor</c> es el <c>NextCursor</c> de la respuesta anterior.</summary>
public sealed record TaskHistoryQuery(
    string? Cursor = null,
    int PageSize = 20);

/// <summary>
/// Ediciones, de la más reciente a la más antigua. <c>NextCursor</c> es null si no hay anteriores.
/// </summary>
public sealed record TaskHistoryPageResponse(
    IReadOnlyList<TaskHistoryEntryResponse> Items,
    string? NextCursor);

/// <summary><paramref name="UserName"/> es el nombre o, si no lo tiene, el correo.</summary>
public sealed record TaskHistoryEntryResponse(
    Guid Id,
    Guid UserId,
    string UserName,
    string? UserPhotoUrl,
    DateTimeOffset CreatedAt,
    IReadOnlyList<TaskFieldChangeResponse> Changes);

/// <summary>
/// La fecha límite va en formato ISO 8601 y la prioridad, con su número. Lo demás son textos.
/// </summary>
/// <param name="OldValueHidden">
/// El valor anterior es de un equipo al que la persona no pertenece, y no se envía.
/// </param>
/// <param name="NewValueHidden">Lo mismo, con el valor nuevo.</param>
/// <param name="CustomFieldName">
/// Nombre que tenía el campo personalizado. Es null en los demás datos.
/// </param>
/// <param name="CustomFieldType">
/// Dice cómo leer los valores: el número usa punto decimal, la fecha es AAAA-MM-DD y una casilla
/// marcada es "true".
/// </param>
public sealed record TaskFieldChangeResponse(
    TaskField Field,
    string? OldValue,
    string? NewValue,
    bool OldValueHidden,
    bool NewValueHidden,
    string? CustomFieldName = null,
    CustomFieldType? CustomFieldType = null);
