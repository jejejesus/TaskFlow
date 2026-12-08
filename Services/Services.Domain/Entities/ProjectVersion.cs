using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class ProjectVersion
{
    public const int MaxNameLength = 60;
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public Project? Project { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public DateTimeOffset? ReleaseDate { get; private set; }

    public ProjectVersionStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private ProjectVersion()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private ProjectVersion(
        Guid projectId,
        string name,
        string? description,
        DateTimeOffset? releaseDate)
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
        ReleaseDate = releaseDate;
        Status = ProjectVersionStatus.Unreleased;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static ProjectVersion Create(
        Guid projectId,
        string name,
        string? description = null,
        DateTimeOffset? releaseDate = null)
    {
        return new ProjectVersion(
            projectId,
            name,
            description,
            releaseDate);
    }

    public void UpdateDetails(
        string name,
        string? description,
        DateTimeOffset? releaseDate)
    {
        Name = NormalizeName(name);
        Description = NormalizeDescription(description);
        ReleaseDate = releaseDate;
        Touch();
    }

    public void Release(DateTimeOffset? releaseDate = null)
    {
        if (Status == ProjectVersionStatus.Archived)
        {
            throw new InvalidOperationException(
                "No se puede publicar una versión archivada.");
        }

        if (Status == ProjectVersionStatus.Released)
        {
            throw new InvalidOperationException(
                "La versión ya fue publicada.");
        }

        Status = ProjectVersionStatus.Released;
        ReleaseDate = releaseDate ?? DateTimeOffset.UtcNow;
        Touch();
    }

    public void Archive()
    {
        if (Status == ProjectVersionStatus.Archived)
        {
            return;
        }

        Status = ProjectVersionStatus.Archived;
        Touch();
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "El nombre de la versión es obligatorio.",
                nameof(name));
        }

        var normalized = name.Trim();

        if (normalized.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"El nombre de la versión no puede superar los {MaxNameLength} caracteres.",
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
                $"La descripción de la versión no puede superar los {MaxDescriptionLength} caracteres.",
                nameof(description));
        }

        return normalized;
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
