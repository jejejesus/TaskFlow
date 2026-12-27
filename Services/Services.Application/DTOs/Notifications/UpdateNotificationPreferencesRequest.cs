namespace Services.Application.DTOs.Notifications;

/// <summary>Las preferencias de tareas que no se envían conservan su valor.</summary>
public sealed record UpdateNotificationPreferencesRequest(
    bool EmailEnabled,
    bool EmailForMentions,
    bool EmailForInvitations,
    bool EmailForTeamActivity,
    bool? EmailForAssignments = null,
    bool? EmailForComments = null,
    bool? EmailForDueDates = null);
