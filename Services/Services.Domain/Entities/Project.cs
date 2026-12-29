using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class Project
{
    public Guid Id { get; private set; }

    public ProjectName Name { get; private set; } = null!;

    /// <summary>Inicio del identificador de sus tareas. Es única dentro de su espacio.</summary>
    public ProjectKey Key { get; private set; } = null!;

    public string? Description { get; private set; }

    public string Color { get; private set; } = "#6366F1";

    /// <summary>Si no está activo, el proyecto y sus tareas son de solo lectura.</summary>
    public ProjectLifecycleStatus Status { get; private set; } = ProjectLifecycleStatus.Active;

    public Guid UserId { get; private set; }

    public Guid? TeamId { get; private set; }

    public Team? Team { get; private set; }

    /// <summary>Equipo o, en un proyecto personal, su dueño.</summary>
    public Guid SpaceId => TeamId ?? UserId;

    public ICollection<TaskItem> Tasks { get; private set; } =
        new List<TaskItem>();

    public ICollection<ProjectStatus> Statuses { get; private set; } =
        new List<ProjectStatus>();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Project()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private Project(
        Guid userId,
        ProjectName name,
        ProjectKey key,
        string? description,
        string color,
        Guid? teamId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Name = name;
        Key = key;
        Description = NormalizeDescription(description);
        Color = NormalizeColor(color);
        TeamId = teamId == Guid.Empty ? null : teamId;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
        Statuses = ProjectStatus.CreateDefaults(Id).ToList();
    }

    /// <summary>Sin clave, usa la que se sugiere a partir del nombre.</summary>
    public static Project Create(
        Guid userId,
        ProjectName name,
        string? description = null,
        string color = "#6366F1",
        Guid? teamId = null,
        ProjectKey? key = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new Project(
            userId,
            name,
            key ?? ProjectKey.Suggest(name.Value),
            description,
            color,
            teamId);
    }

    public void UpdateDetails(
        ProjectName name,
        string? description,
        string color)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
        Description = NormalizeDescription(description);
        Color = NormalizeColor(color);

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeKey(ProjectKey key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (Key == key)
        {
            return;
        }

        Key = key;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Devuelve false si ya estaba en ese estado.</summary>
    public bool ChangeStatus(ProjectLifecycleStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "El estado del proyecto no es válido.");
        }

        if (Status == status)
        {
            return false;
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;

        return true;
    }

    public void AssignToTeam(Guid? teamId)
    {
        TeamId = teamId == Guid.Empty ? null : teamId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();

        if (normalized.Length > 1000)
        {
            throw new ArgumentException(
                "La descripción del proyecto no puede superar los 1000 caracteres.",
                nameof(description));
        }

        return normalized;
    }

    private static string NormalizeColor(string color)
    {
        if (string.IsNullOrWhiteSpace(color))
        {
            throw new ArgumentException(
                "El color del proyecto es obligatorio.",
                nameof(color));
        }

        var normalized = color.Trim();

        if (!System.Text.RegularExpressions.Regex.IsMatch(
                normalized,
                "^#[0-9A-Fa-f]{6}$"))
        {
            throw new ArgumentException(
                "El color debe estar en formato hexadecimal, por ejemplo #6366F1.",
                nameof(color));
        }

        return normalized.ToUpperInvariant();
    }
}