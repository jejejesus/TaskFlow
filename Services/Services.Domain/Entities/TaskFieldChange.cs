using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Un dato que cambió en una edición. Los valores son los textos de ese momento, así que no
/// cambian si después se renombra, por ejemplo, el proyecto.
/// </summary>
public sealed class TaskFieldChange
{
    public Guid Id { get; private set; }

    public Guid EntryId { get; private set; }

    public TaskField Field { get; private set; }

    /// <summary>Nombre que tenía el campo personalizado. Es null en los demás datos.</summary>
    public string? CustomFieldName { get; private set; }

    public CustomFieldType? CustomFieldType { get; private set; }

    /// <summary>Es null si no tenía valor.</summary>
    public string? OldValue { get; private set; }

    /// <summary>Es null si se quedó sin valor.</summary>
    public string? NewValue { get; private set; }

    private TaskFieldChange()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public TaskFieldChange(TaskField field, string? oldValue, string? newValue)
    {
        if (!Enum.IsDefined(field))
        {
            throw new ArgumentOutOfRangeException(nameof(field), "El campo no es válido.");
        }

        Id = Guid.NewGuid();
        Field = field;
        OldValue = oldValue;
        NewValue = newValue;
    }

    public static TaskFieldChange ForCustomField(
        CustomField field,
        string? oldValue,
        string? newValue)
    {
        ArgumentNullException.ThrowIfNull(field);

        return new TaskFieldChange(TaskField.CustomField, oldValue, newValue)
        {
            CustomFieldName = field.Name,
            CustomFieldType = field.Type
        };
    }
}
