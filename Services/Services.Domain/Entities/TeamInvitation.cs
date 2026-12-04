using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class TeamInvitation
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }

    public Guid TeamId { get; private set; }

    public Email Email { get; private set; } = null!;

    public Guid InvitedByUserId { get; private set; }

    public TeamRole Role { get; private set; }

    public TeamInvitationStatus Status { get; private set; }

    public Team? Team { get; private set; }

    public User? InvitedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RespondedAt { get; private set; }

    private TeamInvitation()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private TeamInvitation(
        Guid teamId,
        Email email,
        Guid invitedByUserId,
        TeamRole role,
        DateTimeOffset utcNow,
        TimeSpan lifetime)
    {
        if (teamId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del equipo es obligatorio.",
                nameof(teamId));
        }

        ArgumentNullException.ThrowIfNull(email);

        if (invitedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario que invita es obligatorio.",
                nameof(invitedByUserId));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(
                nameof(role),
                "El rol del equipo no es válido.");
        }

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lifetime),
                "La vigencia de la invitación debe ser positiva.");
        }

        Id = Guid.NewGuid();
        TeamId = teamId;
        Email = email;
        InvitedByUserId = invitedByUserId;
        Role = role;
        Status = TeamInvitationStatus.Pending;
        CreatedAt = utcNow;
        ExpiresAt = utcNow.Add(lifetime);
    }

    public static TeamInvitation Create(
        Guid teamId,
        Email email,
        Guid invitedByUserId,
        TeamRole role,
        DateTimeOffset? utcNow = null,
        TimeSpan? lifetime = null)
    {
        return new TeamInvitation(
            teamId,
            email,
            invitedByUserId,
            role,
            utcNow ?? DateTimeOffset.UtcNow,
            lifetime ?? DefaultLifetime);
    }

    public bool IsExpired(DateTimeOffset utcNow)
    {
        return Status == TeamInvitationStatus.Pending
            && ExpiresAt <= utcNow;
    }

    public bool MarkExpired(DateTimeOffset utcNow)
    {
        if (!IsExpired(utcNow))
        {
            return false;
        }

        Status = TeamInvitationStatus.Expired;
        RespondedAt = utcNow;

        return true;
    }

    public void Accept(DateTimeOffset utcNow)
    {
        EnsurePending(utcNow);

        Status = TeamInvitationStatus.Accepted;
        RespondedAt = utcNow;
    }

    public void Reject(DateTimeOffset utcNow)
    {
        EnsurePending(utcNow);

        Status = TeamInvitationStatus.Rejected;
        RespondedAt = utcNow;
    }

    private void EnsurePending(DateTimeOffset utcNow)
    {
        if (MarkExpired(utcNow))
        {
            throw new InvalidOperationException(
                "La invitación ha expirado.");
        }

        if (Status != TeamInvitationStatus.Pending)
        {
            throw new InvalidOperationException(
                "La invitación ya no está pendiente.");
        }
    }
}
