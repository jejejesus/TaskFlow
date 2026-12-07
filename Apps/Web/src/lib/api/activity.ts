import { apiFetch, type PagedResponse } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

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
}

export const activityEventTypeLabels: Record<ActivityEventType, string> = {
  [ActivityEventType.TeamCreated]: "Equipo creado",
  [ActivityEventType.TeamUpdated]: "Equipo actualizado",
  [ActivityEventType.TeamDeleted]: "Equipo eliminado",
  [ActivityEventType.MemberInvited]: "Invitación enviada",
  [ActivityEventType.MemberJoined]: "Integrante agregado",
  [ActivityEventType.MemberRemoved]: "Integrante eliminado",
  [ActivityEventType.MemberRoleChanged]: "Rol actualizado",
  [ActivityEventType.InvitationAccepted]: "Invitación aceptada",
  [ActivityEventType.InvitationRejected]: "Invitación rechazada",
  [ActivityEventType.InvitationRevoked]: "Invitación revocada",
  [ActivityEventType.ProjectCreated]: "Proyecto creado",
  [ActivityEventType.ProjectUpdated]: "Proyecto actualizado",
  [ActivityEventType.ProjectDeleted]: "Proyecto eliminado",
  [ActivityEventType.TaskCreated]: "Tarea creada",
  [ActivityEventType.TaskUpdated]: "Tarea actualizada",
  [ActivityEventType.TaskStatusChanged]: "Estado de tarea",
  [ActivityEventType.TaskDeleted]: "Tarea eliminada",
  [ActivityEventType.MentionCreated]: "Mención",
};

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

export function buildActivityQuery(query: GetActivityQuery = {}): string {
  const params = new URLSearchParams();
  if (query.Page !== undefined) params.set("Page", String(query.Page));
  if (query.PageSize !== undefined) params.set("PageSize", String(query.PageSize));
  if (query.TeamId) params.set("TeamId", query.TeamId);
  if (query.ProjectId) params.set("ProjectId", query.ProjectId);
  if (query.Type !== undefined) params.set("Type", String(query.Type));
  const value = params.toString();
  return value ? `?${value}` : "";
}

// ============================================
// Servicio de Activity
// ============================================

export const activityApi = {
  /** GET /api/activity */
  list(query: GetActivityQuery = {}): Promise<PagedResponse<ActivityEventResponse>> {
    return apiFetch<PagedResponse<ActivityEventResponse>>(`/activity${buildActivityQuery(query)}`, {
      method: "GET",
    });
  },
};
