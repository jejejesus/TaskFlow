using System.Text.RegularExpressions;
using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Estatus propio de un proyecto. Su grupo no cambia después de crearlo, para que
/// configurarlo no termine ni reabra tareas.
/// </summary>
public sealed class ProjectStatus
{
    public const int MaxNameLength = 50;
    public const int MaxPerProject = 20;

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Nombre en mayúsculas, para que no se repita dentro del proyecto.</summary>
    public string NormalizedName { get; private set; } = null!;

    public string Color { get; private set; } = null!;

    public TaskCurrentStatus Group { get; private set; }

    /// <summary>Orden dentro de su grupo, desde 0.</summary>
    public int Position { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private ProjectStatus()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static ProjectStatus Create(
        Guid projectId,
        string name,
        string color,
        TaskCurrentStatus group,
        int position)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));
        }

        if (!Enum.IsDefined(group))
        {
            throw new ArgumentException("El grupo del estatus no es válido.");
        }

        var status = new ProjectStatus
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Group = group,
            CreatedAt = DateTimeOffset.UtcNow
        };

        status.UpdateDetails(name, color);
        status.MoveTo(position);
        status.UpdatedAt = status.CreatedAt;

        return status;
    }

    /// <summary>Estatus con los que empieza un proyecto.</summary>
    public static IReadOnlyList<ProjectStatus> CreateDefaults(Guid projectId)
    {
        return Enum.GetValues<TaskCurrentStatus>()
            .Select(group => Create(
                projectId,
                DefaultName(group),
                DefaultColor(group),
                group,
                position: 0))
            .ToList();
    }

    /// <summary>También es el nombre que muestran las tareas sin proyecto.</summary>
    public static string DefaultName(TaskCurrentStatus group) => group switch
    {
        TaskCurrentStatus.Todo => "Pendiente",
        TaskCurrentStatus.InProgress => "En progreso",
        TaskCurrentStatus.Done => "Completada",
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    public static string DefaultColor(TaskCurrentStatus group) => group switch
    {
        TaskCurrentStatus.Todo => "#F59E0B",
        TaskCurrentStatus.InProgress => "#3B82F6",
        TaskCurrentStatus.Done => "#10B981",
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    public static string NormalizeName(string? name)
    {
        return (name ?? string.Empty).Trim().ToUpperInvariant();
    }

    public void UpdateDetails(string name, string color)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del estatus es obligatorio.");
        }

        var trimmedName = name.Trim();

        if (trimmedName.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre del estatus no puede superar los {MaxNameLength} caracteres.");
        }

        var trimmedColor = color?.Trim() ?? string.Empty;

        if (!Regex.IsMatch(trimmedColor, "^#[0-9A-Fa-f]{6}$"))
        {
            throw new ArgumentException(
                "El color debe estar en formato hexadecimal, por ejemplo #6366F1.");
        }

        Name = trimmedName;
        NormalizedName = NormalizeName(trimmedName);
        Color = trimmedColor.ToUpperInvariant();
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
