using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class TeamMembership
{
    public Guid Id { get; private set; }

    public Guid TeamId { get; private set; }

    public Guid UserId { get; private set; }

    public TeamRole Role { get; private set; }

    /// <summary>Un Viewer no puede ser responsable de tareas porque no puede modificarlas.</summary>
    public bool CanBeAssigned => Role != TeamRole.Viewer;

    public Team? Team { get; private set; }

    public User? User { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private TeamMembership()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private TeamMembership(Guid teamId, Guid userId, TeamRole role)
    {
        if (teamId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del equipo es obligatorio.",
                nameof(teamId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(
                nameof(role),
                "El rol del equipo no es válido.");
        }

        Id = Guid.NewGuid();
        TeamId = teamId;
        UserId = userId;
        Role = role;
        JoinedAt = DateTimeOffset.UtcNow;
        UpdatedAt = JoinedAt;
    }

    public static TeamMembership Create(
        Guid teamId,
        Guid userId,
        TeamRole role)
    {
        return new TeamMembership(teamId, userId, role);
    }

    public void ChangeRole(TeamRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(
                nameof(role),
                "El rol del equipo no es válido.");
        }

        Role = role;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
