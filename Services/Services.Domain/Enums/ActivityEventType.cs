namespace Services.Domain.Enums;

public enum ActivityEventType
{
    TeamCreated = 1,
    TeamUpdated = 2,
    TeamDeleted = 3,
    MemberInvited = 4,
    MemberJoined = 5,
    MemberRemoved = 6,
    MemberRoleChanged = 7,
    InvitationAccepted = 8,
    InvitationRejected = 9,
    InvitationRevoked = 10,
    ProjectCreated = 11,
    ProjectUpdated = 12,
    ProjectDeleted = 13,
    TaskCreated = 14,
    TaskUpdated = 15,
    TaskStatusChanged = 16,
    TaskDeleted = 17,
    MentionCreated = 18,
    TaskAssigneesChanged = 19,
    TaskCommented = 20,
    TaskAttachmentAdded = 21,
    ProjectStatusChanged = 22,
    TaskRestored = 23,
    TaskPermanentlyDeleted = 24
}
