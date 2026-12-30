import type { ProjectLifecycleStatus } from "./projects";

/** Días que una tarea eliminada se puede restaurar antes de que la API la borre. */
export const TRASH_RETENTION_DAYS = 30;

export const TRASH_SEARCH_MAX_LENGTH = 200;

export interface TrashedTaskResponse {
  id: string;
  /** Null si no tiene proyecto. */
  identifier: string | null;
  title: string;
  statusName: string;
  statusColor: string;
  projectId: string | null;
  projectName: string | null;
  projectColor: string | null;
  projectStatus: ProjectLifecycleStatus | null;
  parentTaskId: string | null;
  parentTaskTitle: string | null;
  /** Hay que restaurar antes la tarea principal. */
  parentIsInTrash: boolean;
  /** Subtareas en la papelera, que se eliminarían con la tarea. */
  subtaskCount: number;
  deletedAt: string;
  deletedById: string;
  deletedByName: string;
  deletedByPhotoUrl: string | null;
  /** Desde cuándo se borra sola. */
  expiresAt: string;
}

export interface GetTrashQuery {
  Page?: number;
  PageSize?: number;
  ProjectId?: string;
  Search?: string;
}

export function buildTrashQuery(query: GetTrashQuery): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined) params.set(key, String(value));
  }
  const value = params.toString();
  return value ? `?${value}` : "";
}
