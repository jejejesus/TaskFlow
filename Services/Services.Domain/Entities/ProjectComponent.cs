namespace Services.Domain.Entities;

public sealed class ProjectComponent
{
    public const int MaxNameLength = 80;
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public Project? Project { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public Guid? LeadUserId { get; private set; }

    public User? LeadUser { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private ProjectComponent()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private ProjectComponent(
        Guid projectId,
        string name,
        string? description,
        Guid? leadUserId)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));
        }

        Id = Guid.NewGuid();
        ProjectId = projectId;
        Name = NormalizeName(name);
        Description = NormalizeDescription(description);
        LeadUserId = NormalizeLeadUserId(leadUserId);
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static ProjectComponent Create(
        Guid projectId,
        string name,
        string? description = null,
        Guid? leadUserId = null)
    {
        return new ProjectComponent(
            projectId,
            name,
            description,
            leadUserId);
    }

    public void UpdateDetails(
        string name,
        string? description,
        Guid? leadUserId)
    {
        Name = NormalizeName(name);
        Description = NormalizeDescription(description);
        LeadUserId = NormalizeLeadUserId(leadUserId);
        Touch();
    }

    public void AssignLead(Guid? leadUserId)
    {
        LeadUserId = NormalizeLeadUserId(leadUserId);
        Touch();
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "El nombre del componente es obligatorio.",
                nameof(name));
        }

        var normalized = name.Trim();

        if (normalized.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre del componente no puede superar los {MaxNameLength} caracteres.",
                nameof(name));
        }

        return normalized;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();

        if (normalized.Length > MaxDescriptionLength)
        {
            throw new ArgumentException(
                $"La descripción del componente no puede superar los {MaxDescriptionLength} caracteres.",
                nameof(description));
        }

        return normalized;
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

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
