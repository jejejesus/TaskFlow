using System.Text.Json;
using Services.Domain.Enums;

namespace Services.Application.DTOs.CustomFields;

/// <param name="Options">Nombres de las opciones, en orden. Solo para el tipo lista.</param>
public sealed record CreateCustomFieldRequest(
    string Name,
    CustomFieldType Type,
    bool IsRequired = false,
    IReadOnlyList<string>? Options = null);

/// <param name="Position">Lugar en el proyecto, desde 0. Sin él, conserva el que tiene.</param>
/// <param name="Options">
/// Todas las opciones, en orden. Las que faltan se eliminan junto con sus valores. Sin la lista,
/// las opciones no cambian.
/// </param>
public sealed record UpdateCustomFieldRequest(
    string Name,
    bool IsRequired,
    int? Position = null,
    IReadOnlyList<CustomFieldOptionRequest>? Options = null);

/// <param name="Id">Sin él, la opción es nueva.</param>
public sealed record CustomFieldOptionRequest(
    string Name,
    Guid? Id = null);

/// <param name="Value">
/// Según el tipo: texto, número, fecha AAAA-MM-DD, identificador de la opción o de la persona,
/// true o false, o un enlace completo. Con null, el campo queda vacío.
/// </param>
public sealed record CustomFieldValueRequest(
    Guid FieldId,
    JsonElement Value);
