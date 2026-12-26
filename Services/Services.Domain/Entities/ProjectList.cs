namespace Services.Domain.Entities;

/// <summary>Agrupa tareas de un proyecto. Es opcional: una tarea puede no tener lista.</summary>
public sealed class ProjectList
{
    public const int MaxNameLength = 50;
    public const int MaxPerProject = 50;

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Nombre en mayúsculas, para que no se repita dentro del proyecto.</summary>
    public string NormalizedName { get; private set; } = null!;

    /// <summary>Orden dentro del proyecto, desde 0.</summary>
    public int Position { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private ProjectList()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static ProjectList Create(Guid projectId, string name, int position)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));
        }

        var list = new ProjectList
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        list.Rename(name);
        list.MoveTo(position);
        list.UpdatedAt = list.CreatedAt;

        return list;
    }

    public static string NormalizeName(string? name)
    {
        return (name ?? string.Empty).Trim().ToUpperInvariant();
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre de la lista es obligatorio.");
        }

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre de la lista no puede superar los {MaxNameLength} caracteres.");
        }

        if (Name == trimmedName)
        {
            return;
        }

        Name = trimmedName;
        NormalizedName = NormalizeName(trimmedName);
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
}
