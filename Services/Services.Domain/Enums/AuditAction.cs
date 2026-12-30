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
    CommentDeleted = 17,
    AttachmentDeleted = 18,
    ProjectStatusChanged = 19,
    TaskRestored = 20,
    TaskPermanentlyDeleted = 21
}
