export type { PagedResponse } from "./helper";

export enum AuditAction {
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
  TaskPermanentlyDeleted = 21,
}

export interface AuditLogResponse {
  id: string;
  teamId: string | null;
  actorUserId: string;
  actorName: string | null;
  action: AuditAction;
  entityType: string;
  entityId: string | null;
  description: string;
  metadata: string | null;
  createdAt: string;
}

export interface GetAuditLogsQuery {
  Page?: number;
  PageSize?: number;
  Action?: AuditAction;
  ActorUserId?: string;
  /** Fecha y hora en formato ISO. */
  From?: string;
  To?: string;
}

export function buildAuditQuery(query: GetAuditLogsQuery): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined) params.set(key, String(value));
  }
  const value = params.toString();
  return value ? `?${value}` : "";
}
