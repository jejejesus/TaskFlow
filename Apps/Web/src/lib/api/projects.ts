export type { PagedResponse } from "./helper";
export { ApiError } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export interface ProjectResponse {
  id: string;
  name: string;
  description: string | null;
  color: string;
  teamId: string | null;
  teamName: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface CreateProjectRequest {
  name: string;
  description?: string | null;
  color?: string;
  teamId?: string | null;
}

export interface UpdateProjectRequest {
  name: string;
  description?: string | null;
  color?: string;
  teamId?: string | null;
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
