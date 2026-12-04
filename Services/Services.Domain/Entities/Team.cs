using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class Team
{
    public const int MaxDescriptionLength = 500;

    public Guid Id { get; private set; }

    public TeamName Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public Guid OwnerId { get; private set; }

    public ICollection<TeamMembership> Memberships { get; private set; } =
        new List<TeamMembership>();

    public ICollection<TeamInvitation> Invitations { get; private set; } =
        new List<TeamInvitation>();

    public ICollection<Project> Projects { get; private set; } =
        new List<Project>();

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Team()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private Team(Guid ownerId, TeamName name, string? description)
    {
        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del propietario es obligatorio.",
                nameof(ownerId));
        }

        ArgumentNullException.ThrowIfNull(name);

        Id = Guid.NewGuid();
        OwnerId = ownerId;
        Name = name;
        Description = NormalizeDescription(description);
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static Team Create(
        Guid ownerId,
        TeamName name,
        string? description = null)
    {
        return new Team(ownerId, name, description);
    }

    public void UpdateDetails(TeamName name, string? description)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
        Description = NormalizeDescription(description);
        UpdatedAt = DateTimeOffset.UtcNow;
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
                $"La descripción del equipo no puede superar los {MaxDescriptionLength} caracteres.",
                nameof(description));
        }

        return normalized;
    }
}
