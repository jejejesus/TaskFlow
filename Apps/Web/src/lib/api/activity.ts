export enum ActivityEventType {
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
  TaskPermanentlyDeleted = 24,
}

/** El equipo y el proyecto son null si el evento no los tiene o si ya se eliminaron. */
export interface ActivityEventResponse {
  id: string;
  type: ActivityEventType;
  message: string;
  actorUserId: string;
  actorName: string | null;
  teamId: string | null;
  teamName: string | null;
  projectId: string | null;
  projectName: string | null;
  projectColor: string | null;
  taskId: string | null;
  metadata: string | null;
  createdAt: string;
}

export interface GetActivityQuery {
  Page?: number;
  PageSize?: number;
  TeamId?: string;
  ProjectId?: string;
  Type?: ActivityEventType;
}

export function buildActivityQuery(query: GetActivityQuery): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined) params.set(key, String(value));
  }
  const value = params.toString();
  return value ? `?${value}` : "";
}
