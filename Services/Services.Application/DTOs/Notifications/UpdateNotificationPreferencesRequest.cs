namespace Services.Application.DTOs.Notifications;

public sealed record UpdateNotificationPreferencesRequest(
    bool EmailEnabled,
    bool EmailForMentions,
    bool EmailForInvitations,
    bool EmailForTeamActivity);
