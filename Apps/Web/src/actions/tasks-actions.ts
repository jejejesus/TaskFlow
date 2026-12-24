"use server";

import { serverProjects, serverTasks } from "@/lib/api/server";
import type { ProjectResponse } from "@/lib/api/projects";
import {
  ApiError,
  parseTaskQuery,
  TASK_DESCRIPTION_MAX_LENGTH,
  TASK_TITLE_MAX_LENGTH,
  TaskPriority,
  taskBoardStatuses,
  type CreateTaskRequest,
  type GetTasksQuery,
  type PagedResponse,
  type TaskCurrentStatus,
  type TaskResponse,
} from "@/lib/api/tasks";

export type ActionResult<T> = { ok: true; data: T } | { ok: false; error: string };

export type ListMyTasksResult = ActionResult<PagedResponse<TaskResponse>>;

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function isGuid(value: unknown): value is string {
  return typeof value === "string" && GUID_PATTERN.test(value);
}

async function toResult<T>(request: () => Promise<T>): Promise<ActionResult<T>> {
  try {
    return { ok: true, data: await request() };
  } catch (error) {
    return {
      ok: false,
      error: error instanceof ApiError ? error.message : "No se pudo conectar con el servidor.",
    };
  }
}

/** Lista las tareas del usuario sin depender de los search params de la página. */
export async function listMyTasks(input: GetTasksQuery): Promise<ListMyTasksResult> {
  const query = parseTaskQuery({
    Page: input?.Page !== undefined ? String(input.Page) : undefined,
    PageSize: input?.PageSize !== undefined ? String(input.PageSize) : undefined,
    Status: input?.Status !== undefined ? String(input.Status) : undefined,
    Priority: input?.Priority !== undefined ? String(input.Priority) : undefined,
    Search: typeof input?.Search === "string" ? input.Search : undefined,
    SortBy: typeof input?.SortBy === "string" ? input.SortBy : undefined,
    SortDirection:
      input?.SortDirection === "desc" || input?.SortDirection === "asc"
        ? input.SortDirection
        : undefined,
  });

  return toResult(() => serverTasks.list(query));
}

/** Todas las tareas del usuario, sin paginar, para el tablero kanban. */
export async function listAllMyTasks(): Promise<ActionResult<TaskResponse[]>> {
  return toResult(() => serverTasks.listAll());
}

export async function listMyProjects(): Promise<ActionResult<ProjectResponse[]>> {
  return toResult(() => serverProjects.list());
}

/** Crea la tarea si `id` es null; de lo contrario, la actualiza. */
export async function saveTask(
  id: string | null,
  input: CreateTaskRequest,
): Promise<ActionResult<TaskResponse>> {
  const title = typeof input?.title === "string" ? input.title.trim() : "";
  const description = typeof input?.description === "string" ? input.description.trim() : "";
  const dueDate = input?.dueDate ?? null;
  const projectId = input?.projectId ?? null;

  if (!title) return { ok: false, error: "El título de la tarea es obligatorio." };
  if (
    (id !== null && !isGuid(id)) ||
    title.length > TASK_TITLE_MAX_LENGTH ||
    description.length > TASK_DESCRIPTION_MAX_LENGTH ||
    typeof input.priority !== "number" ||
    !(input.priority in TaskPriority) ||
    (dueDate !== null && (typeof dueDate !== "string" || Number.isNaN(Date.parse(dueDate)))) ||
    (projectId !== null && !isGuid(projectId))
  ) {
    return { ok: false, error: "Los datos de la tarea no son válidos." };
  }

  const request: CreateTaskRequest = {
    title,
    description: description || null,
    priority: input.priority,
    dueDate,
    projectId,
  };
  return toResult(() => (id ? serverTasks.update(id, request) : serverTasks.create(request)));
}

export async function changeTaskStatus(
  id: string,
  status: TaskCurrentStatus,
): Promise<ActionResult<TaskResponse>> {
  if (!isGuid(id) || !taskBoardStatuses.includes(status)) {
    return { ok: false, error: "El estatus de la tarea no es válido." };
  }
  return toResult(() => serverTasks.changeStatus(id, { status }));
}

export async function deleteTask(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return { ok: false, error: "La tarea no es válida." };
  return toResult(() => serverTasks.remove(id));
}
