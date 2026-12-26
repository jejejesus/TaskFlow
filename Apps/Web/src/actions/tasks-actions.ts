"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { serverProjects, serverTasks } from "@/lib/api/server";
import {
  getReadOnlyProjectIds,
  getTeams,
  markReadOnlyProjects,
  markReadOnlyTasks,
} from "@/lib/api/workspace";
import type { ProjectResponse } from "@/lib/api/projects";
import {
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

export type ListMyTasksResult = ActionResult<PagedResponse<TaskResponse>>;

const INVALID_PROJECT = { ok: false, error: "El proyecto no es válido." } as const;

/** Lista las tareas del usuario, o las de un proyecto, sin depender de los search params. */
export async function listMyTasks(
  input: GetTasksQuery,
  projectId?: string,
): Promise<ListMyTasksResult> {
  if (projectId !== undefined && !isGuid(projectId)) return INVALID_PROJECT;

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

  return toResult(async () => {
    const [page, readOnlyProjects] = await Promise.all([
      projectId ? serverTasks.forProject(projectId, query) : serverTasks.list(query),
      getReadOnlyProjectIds(),
    ]);
    return { ...page, items: markReadOnlyTasks(page.items, readOnlyProjects) };
  });
}

/** Todas las tareas del usuario, o las de un proyecto, sin paginar, para el tablero kanban. */
export async function listAllMyTasks(projectId?: string): Promise<ActionResult<TaskResponse[]>> {
  if (projectId !== undefined && !isGuid(projectId)) return INVALID_PROJECT;

  return toResult(async () => {
    const [tasks, readOnlyProjects] = await Promise.all([
      projectId ? serverTasks.forProjectAll(projectId) : serverTasks.listAll(),
      getReadOnlyProjectIds(),
    ]);
    return markReadOnlyTasks(tasks, readOnlyProjects);
  });
}

/** Todos los proyectos del usuario, incluidos los que solo puede ver. */
export async function listProjectsForFilter(): Promise<ActionResult<ProjectResponse[]>> {
  return toResult(() => serverProjects.list());
}

/** Proyectos donde el usuario puede crear o mover tareas. */
export async function listProjectsForTask(): Promise<ActionResult<ProjectResponse[]>> {
  return toResult(async () => {
    const [projects, teams] = await Promise.all([serverProjects.list(), getTeams()]);
    if (!teams.ok) return projects;
    return markReadOnlyProjects(projects, teams.data).filter((project) => !project.readOnly);
  });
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
