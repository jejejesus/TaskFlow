using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Relación de una persona con los avisos de una tarea. Se conserva cuando deja de seguirla, para
/// no volver a agregarla por una razón que ya se le aplicó.
/// </summary>
public sealed class TaskFollower
{
    public Guid TaskId { get; private set; }

    public Guid UserId { get; private set; }

    public User? User { get; private set; }

    public bool IsFollowing { get; private set; }

    /// <summary>Razones automáticas que ya se aplicaron, aunque haya dejado de seguirla.</summary>
    public FollowReasons AppliedReasons { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private TaskFollower()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private TaskFollower(Guid taskId, Guid userId)
    {
        TaskId = taskId;
        UserId = userId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Crea la relación sin seguir todavía la tarea.</summary>
    public static TaskFollower Create(Guid taskId, Guid userId)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la tarea es obligatorio.",
                nameof(taskId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del seguidor es obligatorio.",
                nameof(userId));
        }

        return new TaskFollower(taskId, userId);
    }

    public void SetFollowing(bool isFollowing)
    {
        if (IsFollowing == isFollowing)
        {
            return;
        }

        IsFollowing = isFollowing;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Sigue la tarea por una razón automática, solo la primera vez que ocurre.</summary>
    public void Apply(FollowReasons reason)
    {
        if (AppliedReasons.HasFlag(reason))
        {
            return;
        }

        AppliedReasons |= reason;
        UpdatedAt = DateTimeOffset.UtcNow;
        IsFollowing = true;
    }
}
