namespace Services.Domain.Enums;

public enum AuditAction
{
    TeamCreated = 1,
    TeamUpdated = 2,
    TeamDeleted = 3,
    MemberInvited = 4,
    MemberInvitationAccepted = 5,
    MemberInvitationRejected = 6,
    MemberInvitationRevoked = 7,
    MemberRemoved = 8,
    MemberRoleChanged = 9,
    ProjectCreated = 10,
    ProjectUpdated = 11,
    ProjectDeleted = 12,
    TaskCreated = 13,
    TaskUpdated = 14,
    TaskDeleted = 15,
    NotificationPreferencesUpdated = 16,
    ProjectStatusChanged = 17,
    ProjectLeadAssigned = 18,
    ProjectSettingsUpdated = 19,
    ProjectComponentCreated = 20,
    ProjectComponentUpdated = 21,
    ProjectComponentDeleted = 22,
    ProjectVersionCreated = 23,
    ProjectVersionUpdated = 24,
    ProjectVersionReleased = 25,
    ProjectVersionArchived = 26,
    ProjectVersionDeleted = 27
}
