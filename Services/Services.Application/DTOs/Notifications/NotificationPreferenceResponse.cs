namespace Services.Application.DTOs.Notifications;

public sealed record NotificationPreferenceResponse(
    Guid UserId,
    bool EmailEnabled,
    bool EmailForMentions,
    bool EmailForInvitations,
    bool EmailForTeamActivity,
    bool EmailForAssignments,
    bool EmailForComments,
    bool EmailForDueDates,
    DateTimeOffset UpdatedAt);
