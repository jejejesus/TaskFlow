import "server-only";

import { cookies } from "next/headers";
import { ApiError, parseApiResponse, type PagedResponse } from "./helper";
import {
  buildTaskQuery,
  type ChangeTaskStatusRequest,
  type CreateTaskRequest,
  type GetTasksQuery,
  type TaskResponse,
  type UpdateTaskRequest,
} from "./tasks";
import type {
  CreateProjectStatusRequest,
  ProjectStatusResponse,
  UpdateProjectStatusRequest,
} from "./statuses";
import type {
  CreateProjectListRequest,
  ProjectListResponse,
  UpdateProjectListRequest,
} from "./lists";
import type {
  CreateCustomFieldRequest,
  CustomFieldResponse,
  TaskMovePreview,
  UpdateCustomFieldRequest,
} from "./custom-fields";
import {
  buildNotificationsQuery,
  type GetNotificationsQuery,
  type NotificationPreferences,
  type NotificationPreferencesResponse,
  type NotificationResponse,
} from "./notifications";
import { buildActivityQuery, type ActivityEventResponse, type GetActivityQuery } from "./activity";
import { buildAuditQuery, type AuditLogResponse, type GetAuditLogsQuery } from "./audit";
import type {
  CreateProjectRequest,
  ProjectLifecycleStatus,
  ProjectResponse,
  ProjectSummaryResponse,
  UpdateProjectRequest,
} from "./projects";
import type {
  CreateTeamInvitationRequest,
  SaveTeamRequest,
  TeamInvitationResponse,
  TeamMemberResponse,
  TeamResponse,
  TeamRole,
} from "./teams";
import type { MentionSuggestionResponse } from "./mentions";
import type { CommentPageResponse, CommentResponse } from "./comments";
import type { AttachmentResponse } from "./attachments";
import type { TaskFollowersResponse } from "./followers";
import type {
  RelatedTaskResponse,
  TaskDependencyResponse,
  TaskDependencyType,
} from "./dependencies";
import type { TaskHistoryPageResponse } from "./history";
import type {
  ChecklistItemResponse,
  ChecklistResponse,
  UpdateChecklistItemRequest,
  UpdateChecklistRequest,
} from "./checklists";
import type { TaskLinkResponse, TaskLinkType } from "./links";
import { buildTrashQuery, type GetTrashQuery, type TrashedTaskResponse } from "./trash";
import { fetchServerApi } from "./fetch-server";

function apiBaseUrl(): string {
  const base = (process.env.API_BASE_URL || "https://localhost:7120/api").replace(/\/+$/, "");
  return base.endsWith("/api") ? base : `${base}/api`;
}

/** Llama a la API con la sesión de la persona y devuelve la respuesta sin leerla. */
export async function serverApiRequest(path: string, init: RequestInit = {}): Promise<Response> {
  const token = (await cookies()).get("auth_token")?.value;
  if (!token) throw new ApiError(401, "Tu sesión ha expirado.");

  const headers = new Headers(init.headers);
  headers.set("Accept", "application/json");
  headers.set("Authorization", `Bearer ${token}`);
  if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");

  try {
    return await fetchServerApi(`${apiBaseUrl()}${path}`, {
      ...init,
      headers,
      cache: "no-store",
    });
  } catch {
    throw new ApiError(0, "No se pudo conectar con el servidor.");
  }
}

export async function serverApiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  return parseApiResponse<T>(await serverApiRequest(path, init));
}

async function listAllTaskPages(
  fetchPage: (query: GetTasksQuery) => Promise<PagedResponse<TaskResponse>>,
): Promise<TaskResponse[]> {
  const items: TaskResponse[] = [];
  let page = 1;
  let totalPages: number;
  do {
    const response = await fetchPage({ Page: page, PageSize: 100 });
    items.push(...response.items);
    totalPages = response.totalPages;
    page++;
  } while (page <= totalPages);
  return items;
}

export const serverTasks = {
  list(query: GetTasksQuery = {}) {
    return serverApiFetch<PagedResponse<TaskResponse>>(`/tasks${buildTaskQuery(query)}`);
  },
  get(id: string) {
    return serverApiFetch<TaskResponse>(`/tasks/${encodeURIComponent(id)}`);
  },
  subtasks(id: string) {
    return serverApiFetch<TaskResponse[]>(`/tasks/${encodeURIComponent(id)}/subtasks`);
  },
  /** Con `projectId` null, la tarea quedaría sin proyecto. */
  movePreview(id: string, projectId: string | null) {
    const query = projectId ? `?projectId=${encodeURIComponent(projectId)}` : "";
    return serverApiFetch<TaskMovePreview>(`/tasks/${encodeURIComponent(id)}/move-preview${query}`);
  },
  forProject(id: string, query: GetTasksQuery = {}) {
    return serverApiFetch<PagedResponse<TaskResponse>>(
      `/projects/${encodeURIComponent(id)}/tasks${buildTaskQuery(query)}`,
    );
  },
  listAll(
    filters: Pick<GetTasksQuery, "WithoutProject" | "AssignedToMe" | "IncludeSubtasks"> = {},
  ): Promise<TaskResponse[]> {
    return listAllTaskPages((query) => serverTasks.list({ ...query, ...filters }));
  },
  forProjectAll(
    id: string,
    filters: Pick<GetTasksQuery, "ListId" | "WithoutList"> = {},
  ): Promise<TaskResponse[]> {
    return listAllTaskPages((query) => serverTasks.forProject(id, { ...query, ...filters }));
  },
  create(request: CreateTaskRequest) {
    return serverApiFetch<TaskResponse>("/tasks", {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(id: string, request: UpdateTaskRequest) {
    return serverApiFetch<TaskResponse>(`/tasks/${encodeURIComponent(id)}`, {
      method: "PUT",
      body: JSON.stringify(request),
    });
  },
  changeStatus(id: string, request: ChangeTaskStatusRequest) {
    return serverApiFetch<TaskResponse>(`/tasks/${encodeURIComponent(id)}/status`, {
      method: "PATCH",
      body: JSON.stringify(request),
    });
  },
  /** La mueve a la papelera, junto con sus subtareas. */
  remove(id: string) {
    return serverApiFetch<void>(`/tasks/${encodeURIComponent(id)}`, { method: "DELETE" });
  },
};

export const serverTrash = {
  list(query: GetTrashQuery = {}) {
    return serverApiFetch<PagedResponse<TrashedTaskResponse>>(`/trash${buildTrashQuery(query)}`);
  },
  get(id: string) {
    return serverApiFetch<TrashedTaskResponse>(`/trash/${encodeURIComponent(id)}`);
  },
  restore(id: string) {
    return serverApiFetch<void>(`/trash/${encodeURIComponent(id)}/restore`, { method: "POST" });
  },
  /** La elimina definitivamente. */
  remove(id: string) {
    return serverApiFetch<void>(`/trash/${encodeURIComponent(id)}`, { method: "DELETE" });
  },
};

export const serverComments = {
  /** Los más recientes o, con `cursor`, los anteriores a los de esa respuesta. */
  list(taskId: string, cursor: string | null = null) {
    const query = cursor ? `?cursor=${encodeURIComponent(cursor)}` : "";
    return serverApiFetch<CommentPageResponse>(`${commentsPath(taskId)}${query}`);
  },
  create(taskId: string, body: string) {
    return serverApiFetch<CommentResponse>(commentsPath(taskId), {
      method: "POST",
      body: JSON.stringify({ body }),
    });
  },
  update(taskId: string, id: string, body: string) {
    return serverApiFetch<CommentResponse>(`${commentsPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "PUT",
      body: JSON.stringify({ body }),
    });
  },
  remove(taskId: string, id: string) {
    return serverApiFetch<void>(`${commentsPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
  addReaction(taskId: string, id: string, emoji: string) {
    return serverApiFetch<CommentResponse>(
      `${commentsPath(taskId)}/${encodeURIComponent(id)}/reactions`,
      { method: "POST", body: JSON.stringify({ emoji }) },
    );
  },
  removeReaction(taskId: string, id: string, emoji: string) {
    return serverApiFetch<CommentResponse>(
      `${commentsPath(taskId)}/${encodeURIComponent(id)}/reactions?emoji=${encodeURIComponent(emoji)}`,
      { method: "DELETE" },
    );
  },
};

export const serverAttachments = {
  list(taskId: string) {
    return serverApiFetch<AttachmentResponse[]>(attachmentsPath(taskId));
  },
  remove(taskId: string, id: string) {
    return serverApiFetch<void>(`${attachmentsPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
};

export const serverFollowers = {
  list(taskId: string) {
    return serverApiFetch<TaskFollowersResponse>(followersPath(taskId));
  },
  follow(taskId: string) {
    return serverApiFetch<TaskFollowersResponse>(`${followersPath(taskId)}/me`, { method: "POST" });
  },
  unfollow(taskId: string) {
    return serverApiFetch<TaskFollowersResponse>(`${followersPath(taskId)}/me`, {
      method: "DELETE",
    });
  },
};

export const serverDependencies = {
  list(taskId: string) {
    return serverApiFetch<TaskDependencyResponse[]>(dependenciesPath(taskId));
  },
  candidates(taskId: string, search: string) {
    return serverApiFetch<RelatedTaskResponse[]>(
      `${dependenciesPath(taskId)}/candidates?search=${encodeURIComponent(search)}`,
    );
  },
  add(taskId: string, type: TaskDependencyType, otherTaskId: string) {
    return serverApiFetch<TaskDependencyResponse>(dependenciesPath(taskId), {
      method: "POST",
      body: JSON.stringify({ type, taskId: otherTaskId }),
    });
  },
  remove(taskId: string, id: string) {
    return serverApiFetch<void>(`${dependenciesPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
};

export const serverLinks = {
  list(taskId: string) {
    return serverApiFetch<TaskLinkResponse[]>(linksPath(taskId));
  },
  candidates(taskId: string, search: string) {
    return serverApiFetch<RelatedTaskResponse[]>(
      `${linksPath(taskId)}/candidates?search=${encodeURIComponent(search)}`,
    );
  },
  add(taskId: string, type: TaskLinkType, otherTaskId: string) {
    return serverApiFetch<TaskLinkResponse>(linksPath(taskId), {
      method: "POST",
      body: JSON.stringify({ type, taskId: otherTaskId }),
    });
  },
  remove(taskId: string, id: string) {
    return serverApiFetch<void>(`${linksPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
};

export const serverChecklists = {
  list(taskId: string) {
    return serverApiFetch<ChecklistResponse[]>(checklistsPath(taskId));
  },
  create(taskId: string, name: string) {
    return serverApiFetch<ChecklistResponse>(checklistsPath(taskId), {
      method: "POST",
      body: JSON.stringify({ name }),
    });
  },
  update(taskId: string, id: string, request: UpdateChecklistRequest) {
    return serverApiFetch<ChecklistResponse>(
      `${checklistsPath(taskId)}/${encodeURIComponent(id)}`,
      { method: "PUT", body: JSON.stringify(request) },
    );
  },
  remove(taskId: string, id: string) {
    return serverApiFetch<void>(`${checklistsPath(taskId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
  addItem(taskId: string, id: string, text: string) {
    return serverApiFetch<ChecklistItemResponse>(
      `${checklistsPath(taskId)}/${encodeURIComponent(id)}/items`,
      { method: "POST", body: JSON.stringify({ text }) },
    );
  },
  updateItem(taskId: string, id: string, itemId: string, request: UpdateChecklistItemRequest) {
    return serverApiFetch<ChecklistItemResponse>(
      `${checklistsPath(taskId)}/${encodeURIComponent(id)}/items/${encodeURIComponent(itemId)}`,
      { method: "PATCH", body: JSON.stringify(request) },
    );
  },
  removeItem(taskId: string, id: string, itemId: string) {
    return serverApiFetch<void>(
      `${checklistsPath(taskId)}/${encodeURIComponent(id)}/items/${encodeURIComponent(itemId)}`,
      { method: "DELETE" },
    );
  },
};

export const serverHistory = {
  /** Los cambios más recientes o, con `cursor`, los anteriores a los de esa respuesta. */
  list(taskId: string, cursor: string | null = null) {
    const query = cursor ? `?cursor=${encodeURIComponent(cursor)}` : "";
    return serverApiFetch<TaskHistoryPageResponse>(
      `/tasks/${encodeURIComponent(taskId)}/history${query}`,
    );
  },
};

function dependenciesPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/dependencies`;
}

function linksPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/links`;
}

function checklistsPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/checklists`;
}

function followersPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/followers`;
}

export function attachmentsPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/attachments`;
}

function commentsPath(taskId: string) {
  return `/tasks/${encodeURIComponent(taskId)}/comments`;
}

export const serverProjects = {
  /** Sin `status`, también los archivados y los cerrados. */
  list(status?: ProjectLifecycleStatus) {
    const query = status === undefined ? "" : `?status=${status}`;
    return serverApiFetch<ProjectResponse[]>(`/projects${query}`);
  },
  listByTeam(teamId: string) {
    return serverApiFetch<ProjectResponse[]>(`/projects?TeamId=${encodeURIComponent(teamId)}`);
  },
  get(id: string) {
    return serverApiFetch<ProjectResponse>(`/projects/${encodeURIComponent(id)}`);
  },
  suggestKey(name: string, teamId: string | null) {
    const params = new URLSearchParams({ name });
    if (teamId) params.set("teamId", teamId);
    return serverApiFetch<{ key: string }>(`/projects/key-suggestion?${params}`);
  },
  summary(id: string) {
    return serverApiFetch<ProjectSummaryResponse>(`/projects/${encodeURIComponent(id)}/summary`);
  },
  create(request: CreateProjectRequest) {
    return serverApiFetch<ProjectResponse>("/projects", {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(id: string, request: UpdateProjectRequest) {
    return serverApiFetch<ProjectResponse>(`/projects/${encodeURIComponent(id)}`, {
      method: "PUT",
      body: JSON.stringify(request),
    });
  },
  changeStatus(id: string, status: ProjectLifecycleStatus) {
    return serverApiFetch<ProjectResponse>(`/projects/${encodeURIComponent(id)}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status }),
    });
  },
  /** Con `includeTrash`, también se eliminan sus tareas que están en la papelera. */
  remove(id: string, includeTrash: boolean) {
    return serverApiFetch<void>(
      `/projects/${encodeURIComponent(id)}?includeTrash=${includeTrash}`,
      { method: "DELETE" },
    );
  },
};

export const serverCustomFields = {
  list(projectId: string) {
    return serverApiFetch<CustomFieldResponse[]>(fieldsPath(projectId));
  },
  create(projectId: string, request: CreateCustomFieldRequest) {
    return serverApiFetch<CustomFieldResponse>(fieldsPath(projectId), {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(projectId: string, id: string, request: UpdateCustomFieldRequest) {
    return serverApiFetch<CustomFieldResponse>(
      `${fieldsPath(projectId)}/${encodeURIComponent(id)}`,
      { method: "PUT", body: JSON.stringify(request) },
    );
  },
  remove(projectId: string, id: string) {
    return serverApiFetch<void>(`${fieldsPath(projectId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
};

function fieldsPath(projectId: string) {
  return `/projects/${encodeURIComponent(projectId)}/fields`;
}

export const serverStatuses = {
  list(projectId: string) {
    return serverApiFetch<ProjectStatusResponse[]>(statusesPath(projectId));
  },
  create(projectId: string, request: CreateProjectStatusRequest) {
    return serverApiFetch<ProjectStatusResponse>(statusesPath(projectId), {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(projectId: string, id: string, request: UpdateProjectStatusRequest) {
    return serverApiFetch<ProjectStatusResponse>(
      `${statusesPath(projectId)}/${encodeURIComponent(id)}`,
      { method: "PUT", body: JSON.stringify(request) },
    );
  },
  remove(projectId: string, id: string, moveTo: string | null) {
    const query = moveTo ? `?moveTo=${encodeURIComponent(moveTo)}` : "";
    return serverApiFetch<void>(`${statusesPath(projectId)}/${encodeURIComponent(id)}${query}`, {
      method: "DELETE",
    });
  },
};

function statusesPath(projectId: string) {
  return `/projects/${encodeURIComponent(projectId)}/statuses`;
}

export const serverLists = {
  list(projectId: string) {
    return serverApiFetch<ProjectListResponse[]>(listsPath(projectId));
  },
  create(projectId: string, request: CreateProjectListRequest) {
    return serverApiFetch<ProjectListResponse>(listsPath(projectId), {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(projectId: string, id: string, request: UpdateProjectListRequest) {
    return serverApiFetch<ProjectListResponse>(
      `${listsPath(projectId)}/${encodeURIComponent(id)}`,
      { method: "PUT", body: JSON.stringify(request) },
    );
  },
  remove(projectId: string, id: string) {
    return serverApiFetch<void>(`${listsPath(projectId)}/${encodeURIComponent(id)}`, {
      method: "DELETE",
    });
  },
};

function listsPath(projectId: string) {
  return `/projects/${encodeURIComponent(projectId)}/lists`;
}

export const serverTeams = {
  list() {
    return serverApiFetch<TeamResponse[]>("/teams");
  },
  get(id: string) {
    return serverApiFetch<TeamResponse>(`/teams/${encodeURIComponent(id)}`);
  },
  create(request: SaveTeamRequest) {
    return serverApiFetch<TeamResponse>("/teams", {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  update(id: string, request: SaveTeamRequest) {
    return serverApiFetch<TeamResponse>(`/teams/${encodeURIComponent(id)}`, {
      method: "PUT",
      body: JSON.stringify(request),
    });
  },
  remove(id: string) {
    return serverApiFetch<void>(`/teams/${encodeURIComponent(id)}`, { method: "DELETE" });
  },
  members(id: string) {
    return serverApiFetch<TeamMemberResponse[]>(`/teams/${encodeURIComponent(id)}/members`);
  },
  changeMemberRole(id: string, userId: string, role: TeamRole) {
    return serverApiFetch<TeamMemberResponse>(
      `/teams/${encodeURIComponent(id)}/members/${encodeURIComponent(userId)}/role`,
      { method: "PUT", body: JSON.stringify({ role }) },
    );
  },
  removeMember(id: string, userId: string) {
    return serverApiFetch<void>(
      `/teams/${encodeURIComponent(id)}/members/${encodeURIComponent(userId)}`,
      { method: "DELETE" },
    );
  },
  /** Hasta diez integrantes cuyo nombre o inicio de correo coincide. */
  searchMentions(id: string, query: string) {
    return serverApiFetch<MentionSuggestionResponse[]>(
      `/teams/${encodeURIComponent(id)}/mentions/search?query=${encodeURIComponent(query)}`,
    );
  },
  /** Solo para administradores del equipo. */
  auditLogs(id: string, query: GetAuditLogsQuery = {}) {
    return serverApiFetch<PagedResponse<AuditLogResponse>>(
      `/teams/${encodeURIComponent(id)}/audit-logs${buildAuditQuery(query)}`,
    );
  },
  /** Solo para administradores del equipo. */
  invitations(id: string) {
    return serverApiFetch<TeamInvitationResponse[]>(`/teams/${encodeURIComponent(id)}/invitations`);
  },
  invite(id: string, request: CreateTeamInvitationRequest) {
    return serverApiFetch<TeamInvitationResponse>(`/teams/${encodeURIComponent(id)}/invitations`, {
      method: "POST",
      body: JSON.stringify(request),
    });
  },
  revokeInvitation(id: string, invitationId: string) {
    return serverApiFetch<void>(
      `/teams/${encodeURIComponent(id)}/invitations/${encodeURIComponent(invitationId)}`,
      { method: "DELETE" },
    );
  },
  /** Invitaciones pendientes de la persona autenticada. */
  myInvitations() {
    return serverApiFetch<TeamInvitationResponse[]>("/teams/invitations/mine");
  },
  acceptInvitation(invitationId: string) {
    return serverApiFetch<TeamResponse>(
      `/teams/invitations/${encodeURIComponent(invitationId)}/accept`,
      { method: "POST" },
    );
  },
  rejectInvitation(invitationId: string) {
    return serverApiFetch<void>(`/teams/invitations/${encodeURIComponent(invitationId)}/reject`, {
      method: "POST",
    });
  },
};

export const serverActivity = {
  /** Actividad de los equipos de la persona y la suya fuera de ellos. */
  list(query: GetActivityQuery = {}) {
    return serverApiFetch<PagedResponse<ActivityEventResponse>>(
      `/activity${buildActivityQuery(query)}`,
    );
  },
};

export const serverNotifications = {
  list(query: GetNotificationsQuery = {}) {
    return serverApiFetch<PagedResponse<NotificationResponse>>(
      `/notifications${buildNotificationsQuery(query)}`,
    );
  },
  unreadCount() {
    return serverApiFetch<{ count: number }>("/notifications/unread-count");
  },
  markAsRead(id: string) {
    return serverApiFetch<NotificationResponse>(`/notifications/${encodeURIComponent(id)}/read`, {
      method: "POST",
    });
  },
  markAllAsRead() {
    return serverApiFetch<void>("/notifications/read-all", { method: "POST" });
  },
  remove(id: string) {
    return serverApiFetch<void>(`/notifications/${encodeURIComponent(id)}`, { method: "DELETE" });
  },
  preferences() {
    return serverApiFetch<NotificationPreferencesResponse>("/notifications/preferences");
  },
  updatePreferences(request: NotificationPreferences) {
    return serverApiFetch<NotificationPreferencesResponse>("/notifications/preferences", {
      method: "PUT",
      body: JSON.stringify(request),
    });
  },
};
