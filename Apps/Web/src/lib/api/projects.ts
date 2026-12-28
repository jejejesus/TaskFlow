export type { PagedResponse } from "./helper";
export { ApiError } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export const PROJECT_NAME_MAX_LENGTH = 150;
export const PROJECT_KEY_MAX_LENGTH = 10;
/** Letras de la A a la Z y números, empezando con letra. */
export const PROJECT_KEY_PATTERN = /^[A-Z][A-Z0-9]{1,9}$/;
export const PROJECT_DESCRIPTION_MAX_LENGTH = 1000;
export const PROJECT_COLOR_PATTERN = /^#[0-9a-f]{6}$/i;

export interface ProjectResponse {
  id: string;
  name: string;
  /** Con ella empiezan los identificadores de sus tareas. */
  key: string;
  description: string | null;
  color: string;
  teamId: string | null;
  teamName: string | null;
  createdAt: string;
  updatedAt: string;
  /** Lo agrega la web cuando el rol en el equipo no permite modificar el proyecto. */
  readOnly?: boolean;
  /** Lo agrega la web: solo un administrador del equipo, o el dueño si es personal. */
  canConfigure?: boolean;
}

export interface CreateProjectRequest {
  name: string;
  /** Sin ella, la API sugiere una para un proyecto nuevo o conserva la actual. */
  key?: string;
  description?: string | null;
  color?: string;
  teamId?: string | null;
}

/** La API no permite cambiar el equipo de un proyecto existente. */
export type UpdateProjectRequest = Omit<CreateProjectRequest, "teamId">;

export interface ProjectSummaryResponse {
  projectId: string;
  projectName: string;
  totalTasks: number;
  completedTasks: number;
  pendingTasks: number;
  progressPercentage: number;
}

// ===== Tipos compartidos con tasks (se importan desde ./tasks) =====
import type { GetTasksQuery } from "./tasks";

// Query params para /api/projects/{id}/tasks
export type GetProjectTasksQuery = GetTasksQuery;
