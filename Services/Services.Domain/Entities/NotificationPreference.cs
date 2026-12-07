namespace Services.Domain.Entities;

public sealed class NotificationPreference
{
    public Guid UserId { get; private set; }

    public bool EmailEnabled { get; private set; }

    public bool EmailForMentions { get; private set; }

    public bool EmailForInvitations { get; private set; }

    public bool EmailForTeamActivity { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public User? User { get; private set; }

    private NotificationPreference()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private NotificationPreference(
        Guid userId,
        bool emailEnabled,
        bool emailForMentions,
        bool emailForInvitations,
        bool emailForTeamActivity,
        DateTimeOffset utcNow)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        UserId = userId;
        EmailEnabled = emailEnabled;
        EmailForMentions = emailForMentions;
        EmailForInvitations = emailForInvitations;
        EmailForTeamActivity = emailForTeamActivity;
        UpdatedAt = utcNow;
    }

    public static NotificationPreference CreateDefault(
        Guid userId,
        DateTimeOffset? utcNow = null)
    {
        return new NotificationPreference(
            userId,
            emailEnabled: true,
            emailForMentions: true,
            emailForInvitations: true,
            emailForTeamActivity: true,
            utcNow ?? DateTimeOffset.UtcNow);
    }

    public void Update(
        bool emailEnabled,
        bool emailForMentions,
        bool emailForInvitations,
        bool emailForTeamActivity,
        DateTimeOffset? utcNow = null)
    {
        EmailEnabled = emailEnabled;
        EmailForMentions = emailForMentions;
        EmailForInvitations = emailForInvitations;
        EmailForTeamActivity = emailForTeamActivity;
        UpdatedAt = utcNow ?? DateTimeOffset.UtcNow;
    }
}
