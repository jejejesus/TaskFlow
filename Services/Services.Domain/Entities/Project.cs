using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class Project
{
    public Guid Id { get; private set; }

    public ProjectName Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public string Color { get; private set; } = "#6366F1";

    public ProjectKey Key { get; private set; } = null!;

    public ProjectStatus Status { get; private set; }

    public ProjectTemplate Template { get; private set; }

    public Guid UserId { get; private set; }

    public Guid? TeamId { get; private set; }

    public Team? Team { get; private set; }

    public Guid? LeadUserId { get; private set; }

    public User? LeadUser { get; private set; }

    public int NextIssueNumber { get; private set; }

    public ProjectSettings? Settings { get; private set; }

    public ICollection<TaskItem> Tasks { get; private set; } =
        new List<TaskItem>();

    public ICollection<ProjectComponent> Components { get; private set; } =
        new List<ProjectComponent>();

    public ICollection<ProjectVersion> Versions { get; private set; } =
        new List<ProjectVersion>();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Project()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private Project(
        Guid userId,
        ProjectName name,
        string? description,
        string color,
        Guid? teamId,
        ProjectKey key,
        ProjectTemplate template,
        Guid? leadUserId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        if (!Enum.IsDefined(template))
        {
            throw new ArgumentOutOfRangeException(
                nameof(template),
                "La plantilla del proyecto no es válida.");
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Name = name;
        Description = NormalizeDescription(description);
        Color = NormalizeColor(color);
        TeamId = teamId == Guid.Empty ? null : teamId;
        Key = key;
        Template = template;
        Status = ProjectStatus.Active;
        LeadUserId = NormalizeLeadUserId(leadUserId) ?? userId;
        NextIssueNumber = 1;
        Settings = ProjectSettings.CreateForTemplate(Id, template);
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static Project Create(
        Guid userId,
        ProjectName name,
        string? description = null,
        string color = "#6366F1",
        Guid? teamId = null,
        ProjectKey? key = null,
        ProjectTemplate template = ProjectTemplate.Kanban,
        Guid? leadUserId = null)
    {
        ArgumentNullException.ThrowIfNull(name);

        return new Project(
            userId,
            name,
            description,
            color,
            teamId,
            key ?? ProjectKey.FromName(name.Value),
            template,
            leadUserId);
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

    public void AssignToTeam(Guid? teamId)
    {
        TeamId = teamId == Guid.Empty ? null : teamId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void AssignLead(Guid? leadUserId)
    {
        LeadUserId = NormalizeLeadUserId(leadUserId);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(ProjectStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "El estado del proyecto no es válido.");
        }

        if (status == ProjectStatus.Deleted)
        {
            throw new InvalidOperationException(
                "El estado Deleted solo se asigna mediante la eliminación del proyecto.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkDeleted()
    {
        Status = ProjectStatus.Deleted;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public int ReserveIssueNumber()
    {
        var issueNumber = NextIssueNumber;
        NextIssueNumber++;
        UpdatedAt = DateTimeOffset.UtcNow;
        return issueNumber;
    }

    public ProjectSettings GetOrCreateSettings()
    {
        Settings ??= ProjectSettings.CreateForTemplate(Id, Template);
        return Settings;
    }

    private static Guid? NormalizeLeadUserId(Guid? leadUserId)
    {
        if (leadUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del responsable no es válido.",
                nameof(leadUserId));
        }

        return leadUserId;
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