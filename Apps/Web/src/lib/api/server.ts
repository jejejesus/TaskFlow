import "server-only";

import { cookies } from "next/headers";
import { ApiError, parseApiResponse, type PagedResponse } from "./helper";
import { buildTaskQuery, type GetTasksQuery, type TaskResponse } from "./tasks";
import type {
  ProjectComponentResponse,
  ProjectResponse,
  ProjectSettingsResponse,
  ProjectVersionResponse,
} from "./projects";
import type { TeamInvitationResponse, TeamMemberResponse, TeamResponse } from "./teams";
import {
  buildActivityQuery,
  type ActivityEventResponse,
  type GetActivityQuery,
} from "./activity";
import {
  buildNotificationQuery,
  type GetNotificationsQuery,
  type NotificationPreferenceResponse,
  type NotificationResponse,
  type NotificationUnreadCountResponse,
} from "./notifications";
import { fetchServerApi } from "./fetch-server";

function apiBaseUrl(): string {
  const base = (process.env.API_BASE_URL || "https://localhost:7120/api").replace(/\/+$/, "");
  return base.endsWith("/api") ? base : `${base}/api`;
}

export async function serverApiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = (await cookies()).get("auth_token")?.value;
  if (!token) throw new ApiError(401, "Tu sesión ha expirado.");

  const headers = new Headers(init.headers);
  headers.set("Accept", "application/json");
  headers.set("Authorization", `Bearer ${token}`);
  if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");

  let response: Response;
  try {
    response = await fetchServerApi(`${apiBaseUrl()}${path}`, {
      ...init,
      headers,
      cache: "no-store",
    });
  } catch {
    throw new ApiError(0, "No se pudo conectar con el servidor.");
  }
  return parseApiResponse<T>(response);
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
  forProject(id: string, query: GetTasksQuery = {}) {
    return serverApiFetch<PagedResponse<TaskResponse>>(
      `/projects/${encodeURIComponent(id)}/tasks${buildTaskQuery(query)}`,
    );
  },
  listAll(): Promise<TaskResponse[]> {
    return listAllTaskPages((query) => serverTasks.list(query));
  },
  forProjectAll(id: string): Promise<TaskResponse[]> {
    return listAllTaskPages((query) => serverTasks.forProject(id, query));
  },
};

export const serverProjects = {
  list() {
    return serverApiFetch<ProjectResponse[]>("/projects");
  },
  listByTeam(teamId: string) {
    return serverApiFetch<ProjectResponse[]>(`/projects?TeamId=${encodeURIComponent(teamId)}`);
  },
  get(id: string) {
    return serverApiFetch<ProjectResponse>(`/projects/${encodeURIComponent(id)}`);
  },
  settings(id: string) {
    return serverApiFetch<ProjectSettingsResponse>(
      `/projects/${encodeURIComponent(id)}/settings`,
    );
  },
  components(id: string) {
    return serverApiFetch<ProjectComponentResponse[]>(
      `/projects/${encodeURIComponent(id)}/components`,
    );
  },
  versions(id: string) {
    return serverApiFetch<ProjectVersionResponse[]>(
      `/projects/${encodeURIComponent(id)}/versions`,
    );
  },
};

export const serverTeams = {
  list() {
    return serverApiFetch<TeamResponse[]>("/teams");
  },
  get(id: string) {
    return serverApiFetch<TeamResponse>(`/teams/${encodeURIComponent(id)}`);
  },
  members(id: string) {
    return serverApiFetch<TeamMemberResponse[]>(`/teams/${encodeURIComponent(id)}/members`);
  },
  invitations(id: string) {
    return serverApiFetch<TeamInvitationResponse[]>(`/teams/${encodeURIComponent(id)}/invitations`);
  },
  myInvitations() {
    return serverApiFetch<TeamInvitationResponse[]>("/teams/invitations/mine");
  },
};

export const serverActivity = {
  list(query: GetActivityQuery = {}) {
    return serverApiFetch<PagedResponse<ActivityEventResponse>>(
      `/activity${buildActivityQuery(query)}`,
    );
  },
};

export const serverNotifications = {
  list(query: GetNotificationsQuery = {}) {
    return serverApiFetch<PagedResponse<NotificationResponse>>(
      `/notifications${buildNotificationQuery(query)}`,
    );
  },
  unreadCount() {
    return serverApiFetch<NotificationUnreadCountResponse>("/notifications/unread-count");
  },
  preferences() {
    return serverApiFetch<NotificationPreferenceResponse>("/notifications/preferences");
  },
};
