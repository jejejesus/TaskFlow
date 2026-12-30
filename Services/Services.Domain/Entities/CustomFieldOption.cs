namespace Services.Domain.Entities;

/// <summary>Opción de un campo personalizado de tipo lista.</summary>
public sealed class CustomFieldOption
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }

    public Guid FieldId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Orden dentro del campo, desde 0.</summary>
    public int Position { get; private set; }

    private CustomFieldOption()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    internal CustomFieldOption(Guid fieldId, string name, int position)
    {
        Id = Guid.NewGuid();
        FieldId = fieldId;
        Update(name, position);
    }

    internal void Update(string name, int position)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre de la opción es obligatorio.");
        }

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre de la opción no puede superar los {MaxNameLength} caracteres.");
        }

        Name = trimmedName;
        Position = position;
    }
}
