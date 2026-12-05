namespace Services.Application.DTOs.Notifications;

public sealed record NotificationPreferenceResponse(
    Guid UserId,
    bool EmailEnabled,
    bool EmailForMentions,
    bool EmailForInvitations,
    bool EmailForTeamActivity,
    DateTimeOffset UpdatedAt);
