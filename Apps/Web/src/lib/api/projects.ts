import { apiFetch } from "./helper";

export type { PagedResponse } from "./helper";
export { ApiError } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export enum ProjectStatus {
  Active = 1,
  Archived = 2,
  Closed = 3,
  Deleted = 4,
}

export enum ProjectTemplate {
  Kanban = 1,
  Scrum = 2,
  SimpleTaskManagement = 3,
}

export enum ProjectVersionStatus {
  Unreleased = 1,
  Released = 2,
  Archived = 3,
}

export const projectStatusLabels: Record<ProjectStatus, string> = {
  [ProjectStatus.Active]: "Activo",
  [ProjectStatus.Archived]: "Archivado",
  [ProjectStatus.Closed]: "Cerrado",
  [ProjectStatus.Deleted]: "Eliminado",
};

export const projectTemplateLabels: Record<ProjectTemplate, string> = {
  [ProjectTemplate.Kanban]: "Kanban",
  [ProjectTemplate.Scrum]: "Scrum",
  [ProjectTemplate.SimpleTaskManagement]: "Gestión simple de tareas",
};

export const projectTemplateDescriptions: Record<ProjectTemplate, string> = {
  [ProjectTemplate.Kanban]: "Tablero, componentes y versiones.",
  [ProjectTemplate.Scrum]: "Tablero, componentes, versiones y sprints.",
  [ProjectTemplate.SimpleTaskManagement]: "Solo tareas, sin tablero ni versiones.",
};

export const projectVersionStatusLabels: Record<ProjectVersionStatus, string> = {
  [ProjectVersionStatus.Unreleased]: "Sin publicar",
  [ProjectVersionStatus.Released]: "Publicada",
  [ProjectVersionStatus.Archived]: "Archivada",
};

export interface ProjectSettingsResponse {
  enableBoard: boolean;
  enableSprints: boolean;
  enableComponents: boolean;
  enableVersions: boolean;
}

export interface UpdateProjectSettingsRequest {
  enableBoard: boolean;
  enableSprints: boolean;
  enableComponents: boolean;
  enableVersions: boolean;
}

export interface ProjectResponse {
  id: string;
  name: string;
  description: string | null;
  color: string;
  teamId: string | null;
  teamName: string | null;
  key: string;
  status: ProjectStatus;
  template: ProjectTemplate;
  leadUserId: string | null;
  leadName: string | null;
  settings: ProjectSettingsResponse;
  createdAt: string;
  updatedAt: string;
}

export interface CreateProjectRequest {
  name: string;
  description?: string | null;
  color?: string;
  teamId?: string | null;
  key?: string | null;
  template?: ProjectTemplate;
  leadUserId?: string | null;
}

export interface UpdateProjectRequest {
  name: string;
  description?: string | null;
  color?: string;
  teamId?: string | null;
}

export interface ProjectComponentResponse {
  id: string;
  projectId: string;
  name: string;
  description: string | null;
  leadUserId: string | null;
  leadName: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface CreateProjectComponentRequest {
  name: string;
  description?: string | null;
  leadUserId?: string | null;
}

export interface UpdateProjectComponentRequest {
  name: string;
  description?: string | null;
  leadUserId?: string | null;
}

export interface ProjectVersionResponse {
  id: string;
  projectId: string;
  name: string;
  description: string | null;
  releaseDate: string | null;
  status: ProjectVersionStatus;
  createdAt: string;
  updatedAt: string;
}

export interface CreateProjectVersionRequest {
  name: string;
  description?: string | null;
  releaseDate?: string | null;
}

export interface UpdateProjectVersionRequest {
  name: string;
  description?: string | null;
  releaseDate?: string | null;
}

export interface ProjectSummaryResponse {
  projectId: string;
  projectName: string;
  totalTasks: number;
  completedTasks: number;
  pendingTasks: number;
  progressPercentage: number;
}

// ===== Tipos compartidos con tasks (se importan desde ./tasks) =====
import { buildTaskQuery } from "./tasks";
import type { PagedResponse, TaskResponse, GetTasksQuery } from "./tasks";

// Query params para /api/projects/{id}/tasks
export type GetProjectTasksQuery = GetTasksQuery;

// ============================================
// Servicio de Projects
// ============================================

export const projectsApi = {
  /** POST /api/projects */
  create(body: CreateProjectRequest): Promise<ProjectResponse> {
    return apiFetch<ProjectResponse>("/projects", { method: "POST", body: JSON.stringify(body) });
  },

  /** GET /api/projects */
  list(): Promise<ProjectResponse[]> {
    return apiFetch<ProjectResponse[]>("/projects", { method: "GET" });
  },

  /** GET /api/projects?TeamId={teamId} */
  listByTeam(teamId: string): Promise<ProjectResponse[]> {
    return apiFetch<ProjectResponse[]>(`/projects?TeamId=${encodeURIComponent(teamId)}`, {
      method: "GET",
    });
  },

  /** GET /api/projects/{id} */
  getById(id: string): Promise<ProjectResponse> {
    return apiFetch<ProjectResponse>(`/projects/${id}`, { method: "GET" });
  },

  /** PUT /api/projects/{id} */
  update(id: string, body: UpdateProjectRequest): Promise<ProjectResponse> {
    return apiFetch<ProjectResponse>(`/projects/${id}`, {
      method: "PUT",
      body: JSON.stringify(body),
    });
  },

  /** DELETE /api/projects/{id} */
  remove(id: string): Promise<void> {
    return apiFetch<void>(`/projects/${id}`, { method: "DELETE" });
  },

  /** PATCH /api/projects/{id}/status */
  changeStatus(id: string, status: ProjectStatus): Promise<ProjectResponse> {
    return apiFetch<ProjectResponse>(`/projects/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status }),
    });
  },

  /** PUT /api/projects/{id}/lead */
  assignLead(id: string, leadUserId: string): Promise<ProjectResponse> {
    return apiFetch<ProjectResponse>(`/projects/${id}/lead`, {
      method: "PUT",
      body: JSON.stringify({ leadUserId }),
    });
  },

  /** GET /api/projects/{id}/settings */
  getSettings(id: string): Promise<ProjectSettingsResponse> {
    return apiFetch<ProjectSettingsResponse>(`/projects/${id}/settings`, { method: "GET" });
  },

  /** PUT /api/projects/{id}/settings */
  updateSettings(
    id: string,
    body: UpdateProjectSettingsRequest,
  ): Promise<ProjectSettingsResponse> {
    return apiFetch<ProjectSettingsResponse>(`/projects/${id}/settings`, {
      method: "PUT",
      body: JSON.stringify(body),
    });
  },

  /** GET /api/projects/{id}/components */
  listComponents(id: string): Promise<ProjectComponentResponse[]> {
    return apiFetch<ProjectComponentResponse[]>(`/projects/${id}/components`, { method: "GET" });
  },

  /** POST /api/projects/{id}/components */
  createComponent(
    id: string,
    body: CreateProjectComponentRequest,
  ): Promise<ProjectComponentResponse> {
    return apiFetch<ProjectComponentResponse>(`/projects/${id}/components`, {
      method: "POST",
      body: JSON.stringify(body),
    });
  },

  /** PUT /api/projects/{id}/components/{componentId} */
  updateComponent(
    id: string,
    componentId: string,
    body: UpdateProjectComponentRequest,
  ): Promise<ProjectComponentResponse> {
    return apiFetch<ProjectComponentResponse>(`/projects/${id}/components/${componentId}`, {
      method: "PUT",
      body: JSON.stringify(body),
    });
  },

  /** DELETE /api/projects/{id}/components/{componentId} */
  removeComponent(id: string, componentId: string): Promise<void> {
    return apiFetch<void>(`/projects/${id}/components/${componentId}`, { method: "DELETE" });
  },

  /** GET /api/projects/{id}/versions */
  listVersions(id: string): Promise<ProjectVersionResponse[]> {
    return apiFetch<ProjectVersionResponse[]>(`/projects/${id}/versions`, { method: "GET" });
  },

  /** POST /api/projects/{id}/versions */
  createVersion(id: string, body: CreateProjectVersionRequest): Promise<ProjectVersionResponse> {
    return apiFetch<ProjectVersionResponse>(`/projects/${id}/versions`, {
      method: "POST",
      body: JSON.stringify(body),
    });
  },

  /** PUT /api/projects/{id}/versions/{versionId} */
  updateVersion(
    id: string,
    versionId: string,
    body: UpdateProjectVersionRequest,
  ): Promise<ProjectVersionResponse> {
    return apiFetch<ProjectVersionResponse>(`/projects/${id}/versions/${versionId}`, {
      method: "PUT",
      body: JSON.stringify(body),
    });
  },

  /** POST /api/projects/{id}/versions/{versionId}/release */
  releaseVersion(id: string, versionId: string, releaseDate?: string | null): Promise<ProjectVersionResponse> {
    return apiFetch<ProjectVersionResponse>(`/projects/${id}/versions/${versionId}/release`, {
      method: "POST",
      body: JSON.stringify({ releaseDate: releaseDate ?? null }),
    });
  },

  /** POST /api/projects/{id}/versions/{versionId}/archive */
  archiveVersion(id: string, versionId: string): Promise<ProjectVersionResponse> {
    return apiFetch<ProjectVersionResponse>(`/projects/${id}/versions/${versionId}/archive`, {
      method: "POST",
    });
  },

  /** DELETE /api/projects/{id}/versions/{versionId} */
  removeVersion(id: string, versionId: string): Promise<void> {
    return apiFetch<void>(`/projects/${id}/versions/${versionId}`, { method: "DELETE" });
  },

  /** GET /api/projects/{id}/tasks */
  getTasks(id: string, query: GetProjectTasksQuery = {}): Promise<PagedResponse<TaskResponse>> {
    return apiFetch<PagedResponse<TaskResponse>>(`/projects/${id}/tasks${buildTaskQuery(query)}`, {
      method: "GET",
    });
  },

  /** GET /api/projects/{id}/summary */
  getSummary(id: string): Promise<ProjectSummaryResponse> {
    return apiFetch<ProjectSummaryResponse>(`/projects/${id}/summary`, { method: "GET" });
  },
};
