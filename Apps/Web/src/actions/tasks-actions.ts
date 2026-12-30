"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { serverProjects, serverTasks } from "@/lib/api/server";
import {
  getReadOnlyProjectIds,
  getTeams,
  markReadOnlyProjects,
  markReadOnlyTasks,
} from "@/lib/api/workspace";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";
import { parseListFilter, toListQuery, type ListFilterValue } from "@/lib/api/lists";
import { toStatusRequest } from "@/lib/api/statuses";
import {
  ASSIGNED_TO_ME,
  parseTaskQuery,
  TASK_DESCRIPTION_MAX_LENGTH,
  TASK_TITLE_MAX_LENGTH,
  TaskPriority,
  UNASSIGNED,
  type CreateTaskRequest,
  type GetTasksQuery,
  type PagedResponse,
  type ParentTask,
  type TaskListQuery,
  type TaskResponse,
} from "@/lib/api/tasks";

export type ListMyTasksResult = ActionResult<PagedResponse<TaskResponse>>;

const INVALID_PROJECT = { ok: false, error: "El proyecto no es válido." } as const;

/** Lista las tareas del usuario, o las de un proyecto, sin depender de los search params. */
export async function listMyTasks(
  input: TaskListQuery,
  projectId?: string,
): Promise<ListMyTasksResult> {
  if (projectId !== undefined && !isGuid(projectId)) return INVALID_PROJECT;
  const assignee = input?.Assignee;
  if (
    assignee !== undefined &&
    assignee !== ASSIGNED_TO_ME &&
    assignee !== UNASSIGNED &&
    !isGuid(assignee)
  ) {
    return { ok: false, error: "El responsable no es válido." };
  }

  const filters = parseTaskQuery({
    Page: input?.Page !== undefined ? String(input.Page) : undefined,
    PageSize: input?.PageSize !== undefined ? String(input.PageSize) : undefined,
    Status: input?.Status !== undefined ? String(input.Status) : undefined,
    StatusId: input?.StatusId,
    Priority: input?.Priority !== undefined ? String(input.Priority) : undefined,
    Search: typeof input?.Search === "string" ? input.Search : undefined,
    SortBy: typeof input?.SortBy === "string" ? input.SortBy : undefined,
    SortDirection:
      input?.SortDirection === "desc" || input?.SortDirection === "asc"
        ? input.SortDirection
        : undefined,
  });

  return toResult(async () => {
    const query: GetTasksQuery = {
      ...filters,
      AssignedToMe: assignee === ASSIGNED_TO_ME,
      AssigneeId: isGuid(assignee) ? assignee : undefined,
      Unassigned: assignee === UNASSIGNED,
      ...toListQuery(parseListFilter(input?.List)),
      // Sin filtros solo se ven las tareas principales. Al buscar, una subtarea también cuenta.
      IncludeSubtasks:
        assignee !== undefined ||
        filters.Search !== undefined ||
        filters.Status !== undefined ||
        filters.StatusId !== undefined ||
        filters.Priority !== undefined,
    };
    const [page, readOnlyProjects] = await Promise.all([
      projectId ? serverTasks.forProject(projectId, query) : serverTasks.list(query),
      getReadOnlyProjectIds(),
    ]);
    return { ...page, items: markReadOnlyTasks(page.items, readOnlyProjects) };
  });
}

/**
 * Todas las tareas a las que tiene acceso el usuario, o las de un proyecto, sin paginar, para el
 * tablero kanban. Con `onlyMine`, las que tiene asignadas, también si son subtareas.
 */
export async function listAllMyTasks(
  projectId?: string,
  list?: ListFilterValue,
  onlyMine = false,
): Promise<ActionResult<TaskResponse[]>> {
  if (projectId !== undefined && !isGuid(projectId)) return INVALID_PROJECT;

  return toResult(async () => {
    const [tasks, readOnlyProjects] = await Promise.all([
      projectId
        ? serverTasks.forProjectAll(projectId, toListQuery(parseListFilter(list)))
        : serverTasks.listAll(onlyMine ? { AssignedToMe: true, IncludeSubtasks: true } : {}),
      getReadOnlyProjectIds(),
    ]);
    return markReadOnlyTasks(tasks, readOnlyProjects);
  });
}

/** Tareas del mismo proyecto, o sin proyecto, de las que `task` puede ser subtarea. */
export async function listParentCandidates(
  task: Pick<TaskResponse, "id" | "projectId">,
): Promise<ActionResult<ParentTask[]>> {
  const id = task?.id;
  const projectId = task?.projectId ?? null;
  if (projectId !== null && !isGuid(projectId)) return INVALID_PROJECT;

  return toResult(async () => {
    const tasks = projectId
      ? await serverTasks.forProjectAll(projectId)
      : await serverTasks.listAll({ WithoutProject: true });
    return tasks.filter((candidate) => candidate.id !== id);
  });
}

/** Convierte la tarea en subtarea de otra o, con null, en una tarea principal. */
export async function setTaskParent(
  id: string,
  parentTaskId: string | null,
): Promise<ActionResult<TaskResponse>> {
  if (!isGuid(id) || (parentTaskId !== null && !isGuid(parentTaskId))) {
    return { ok: false, error: "La tarea no es válida." };
  }
  return toResult(async () => {
    // La API guarda la tarea completa, así que se parte de sus datos más recientes. Sin estatus,
    // responsables ni campos personalizados, conserva los que tiene.
    const task = await serverTasks.get(id);
    return serverTasks.update(id, {
      title: task.title,
      description: task.description,
      priority: task.priority,
      dueDate: task.dueDate,
      projectId: parentTaskId ? null : task.projectId,
      listId: parentTaskId ? null : task.listId,
      parentTaskId,
    });
  });
}

/** Proyectos activos del usuario, incluidos los que solo puede ver. */
export async function listProjectsForFilter(): Promise<ActionResult<ProjectResponse[]>> {
  return toResult(() => serverProjects.list(ProjectLifecycleStatus.Active));
}

/** Proyectos activos donde el usuario puede crear o mover tareas. */
export async function listProjectsForTask(): Promise<ActionResult<ProjectResponse[]>> {
  return toResult(async () => {
    const [projects, teams] = await Promise.all([
      serverProjects.list(ProjectLifecycleStatus.Active),
      getTeams(),
    ]);
    if (!teams.ok) return projects;
    return markReadOnlyProjects(projects, teams.data).filter((project) => !project.readOnly);
  });
}

/**
 * Crea la tarea si `id` es null; de lo contrario, la actualiza. `statusValue` es el valor de una
 * `StatusOption`; sin él, la API elige el estatus.
 */
export async function saveTask(
  id: string | null,
  input: Omit<CreateTaskRequest, "status" | "statusId">,
  statusValue: string | null = null,
): Promise<ActionResult<TaskResponse>> {
  const title = typeof input?.title === "string" ? input.title.trim() : "";
  const description = typeof input?.description === "string" ? input.description.trim() : "";
  const dueDate = input?.dueDate ?? null;
  const projectId = input?.projectId ?? null;
  const listId = input?.listId ?? null;
  const parentTaskId = input?.parentTaskId ?? null;

  const assigneeIds = input?.assigneeIds;
  const customFields = input?.customFields;

  const status = statusValue === null ? undefined : toStatusRequest(statusValue);

  if (!title) return { ok: false, error: "El título de la tarea es obligatorio." };
  if (
    (id !== null && !isGuid(id)) ||
    title.length > TASK_TITLE_MAX_LENGTH ||
    description.length > TASK_DESCRIPTION_MAX_LENGTH ||
    typeof input.priority !== "number" ||
    !(input.priority in TaskPriority) ||
    (dueDate !== null && (typeof dueDate !== "string" || Number.isNaN(Date.parse(dueDate)))) ||
    (projectId !== null && !isGuid(projectId)) ||
    (listId !== null && !isGuid(listId)) ||
    (parentTaskId !== null && !isGuid(parentTaskId)) ||
    (assigneeIds !== undefined &&
      !(Array.isArray(assigneeIds) && assigneeIds.every((userId) => isGuid(userId)))) ||
    (customFields !== undefined &&
      !(
        Array.isArray(customFields) &&
        customFields.every(
          (field) =>
            isGuid(field?.fieldId) &&
            (field.value === null || ["string", "number", "boolean"].includes(typeof field.value)),
        )
      )) ||
    status === null
  ) {
    return { ok: false, error: "Los datos de la tarea no son válidos." };
  }

  const request: CreateTaskRequest = {
    title,
    description: description || null,
    priority: input.priority,
    dueDate,
    projectId,
    listId,
    parentTaskId,
    assigneeIds,
    customFields: customFields?.map(({ fieldId, value }) => ({ fieldId, value })),
    ...status,
  };
  return toResult(() => (id ? serverTasks.update(id, request) : serverTasks.create(request)));
}

/** `value` es el valor de una `StatusOption`: un estatus del proyecto o un grupo. */
export async function changeTaskStatus(
  id: string,
  value: string,
): Promise<ActionResult<TaskResponse>> {
  const request = toStatusRequest(value);
  if (!isGuid(id) || !request) {
    return { ok: false, error: "El estatus de la tarea no es válido." };
  }
  return toResult(() => serverTasks.changeStatus(id, request));
}

/** Indica si la tarea existe y la persona todavía tiene acceso. */
export async function checkTask(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return { ok: false, error: "La tarea no es válida." };
  return toResult(async () => {
    await serverTasks.get(id);
  });
}

/** La mueve a la papelera. */
export async function deleteTask(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return { ok: false, error: "La tarea no es válida." };
  return toResult(() => serverTasks.remove(id));
}
