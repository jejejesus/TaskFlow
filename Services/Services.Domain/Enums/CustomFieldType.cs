namespace Services.Domain.Enums;

/// <summary>Tipo de un campo personalizado. El número se guarda en la base de datos.</summary>
public enum CustomFieldType
{
    Text = 1,
    Number = 2,
    Date = 3,

    /// <summary>Una de las opciones del campo.</summary>
    List = 4,

    Checkbox = 5,

    /// <summary>Un integrante del equipo o, en un proyecto personal, su dueño.</summary>
    Person = 6,

    Link = 7
}
