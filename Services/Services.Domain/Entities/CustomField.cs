using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Dato que un proyecto agrega a sus tareas. Su tipo no cambia después de crearlo, para que los
/// valores guardados siempre sean válidos.
/// </summary>
public sealed class CustomField
{
    public const int MaxNameLength = 50;
    public const int MaxPerProject = 30;
    public const int MaxOptions = 50;

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Nombre en mayúsculas, para que no se repita dentro del proyecto.</summary>
    public string NormalizedName { get; private set; } = null!;

    public CustomFieldType Type { get; private set; }

    public bool IsRequired { get; private set; }

    /// <summary>Orden dentro del proyecto, desde 0.</summary>
    public int Position { get; private set; }

    /// <summary>Solo las tiene un campo de tipo lista.</summary>
    public ICollection<CustomFieldOption> Options { get; private set; } =
        new List<CustomFieldOption>();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private CustomField()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static CustomField Create(
        Guid projectId,
        string name,
        CustomFieldType type,
        bool isRequired,
        int position,
        IReadOnlyList<string>? options = null)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("El tipo del campo no es válido.");
        }

        var field = new CustomField
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Type = type,
            CreatedAt = DateTimeOffset.UtcNow
        };

        field.UpdateDetails(name, isRequired);
        field.MoveTo(position);

        if (type == CustomFieldType.List || options is { Count: > 0 })
        {
            field.SetOptions((options ?? [])
                .Select(option => ((Guid?)null, option))
                .ToList());
        }

        field.UpdatedAt = field.CreatedAt;

        return field;
    }

    public static string NormalizeName(string? name)
    {
        return (name ?? string.Empty).Trim().ToUpperInvariant();
    }

    public void UpdateDetails(string name, bool isRequired)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del campo es obligatorio.");
        }

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre del campo no puede superar los {MaxNameLength} caracteres.");
        }

        if (isRequired && Type == CustomFieldType.Checkbox)
        {
            throw new ArgumentException(
                "Una casilla no puede ser obligatoria, porque sin marcar ya es una respuesta.");
        }

        Name = trimmedName;
        NormalizedName = NormalizeName(trimmedName);
        IsRequired = isRequired;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MoveTo(int position)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);

        if (Position == position)
        {
            return;
        }

        Position = position;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Deja solo estas opciones, en este orden. Las que no llevan identificador son nuevas.
    /// Devuelve las que se quitaron.
    /// </summary>
    public IReadOnlyList<CustomFieldOption> SetOptions(
        IReadOnlyList<(Guid? Id, string Name)> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (Type != CustomFieldType.List)
        {
            throw new ArgumentException("Solo un campo de tipo lista tiene opciones.");
        }

        if (options.Count is 0 or > MaxOptions)
        {
            throw new ArgumentException(
                $"Una lista debe tener entre 1 y {MaxOptions} opciones.");
        }

        if (options.DistinctBy(option => NormalizeName(option.Name)).Count() != options.Count)
        {
            throw new ArgumentException("Las opciones de una lista no se pueden repetir.");
        }

        var ids = options.Select(option => option.Id).OfType<Guid>().ToList();

        if (ids.Distinct().Count() != ids.Count
            || ids.Any(id => Options.All(option => option.Id != id)))
        {
            throw new ArgumentException(
                "Una de las opciones ya no existe. Recarga la página.");
        }

        var removed = Options.Where(option => !ids.Contains(option.Id)).ToList();

        foreach (var option in removed)
        {
            Options.Remove(option);
        }

        for (var index = 0; index < options.Count; index++)
        {
            var (id, name) = options[index];

            if (id is null)
            {
                Options.Add(new CustomFieldOption(Id, name, index));
            }
            else
            {
                Options.First(option => option.Id == id).Update(name, index);
            }
        }

        UpdatedAt = DateTimeOffset.UtcNow;

        return removed;
    }
}
