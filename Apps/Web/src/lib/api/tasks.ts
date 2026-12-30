import { isGuid } from "./action-result";
import type { CustomFieldValue, CustomFieldValueRequest } from "./custom-fields";
import type { ListFilterValue } from "./lists";
import type { ProjectLifecycleStatus } from "./projects";

export type { PagedResponse } from "./helper";
export { ApiError } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

/** Grupo al que pertenece cada estatus: pendiente, activo o terminado. */
export enum TaskCurrentStatus {
  Todo = 1,
  InProgress = 2,
  Done = 3,
}

/** Grupos que acepta la API, en orden. */
export const taskBoardStatuses: TaskCurrentStatus[] = [
  TaskCurrentStatus.Todo,
  TaskCurrentStatus.InProgress,
  TaskCurrentStatus.Done,
];

export const TASK_TITLE_MAX_LENGTH = 200;
export const TASK_DESCRIPTION_MAX_LENGTH = 2000;

export enum TaskPriority {
  Low = 1,
  Medium = 2,
  High = 3,
  Urgent = 4,
}

export enum TaskAllowedSortFields {
  CreatedAt = "",
  Title = "title",
  DueDate = "duedate",
  Priority = "priority",
  Status = "status",
}

export interface TaskAssigneeResponse {
  userId: string;
  /** Nombre o, si no lo tiene, correo. */
  name: string;
  profilePhotoUrl: string | null;
}

export interface TaskResponse {
  id: string;
  /** Clave del proyecto y número, como WEB-42; null en las tareas sin proyecto. */
  identifier: string | null;
  title: string;
  description: string | null;
  /** Grupo del estatus. */
  status: TaskCurrentStatus;
  /** Estatus del proyecto; null en las tareas sin proyecto. */
  statusId: string | null;
  statusName: string;
  statusColor: string;
  priority: TaskPriority;
  dueDate: string | null;
  /** Cuándo se empezó y se terminó en realidad. Las calcula la API; null si no se saben. */
  startedAt: string | null;
  completedAt: string | null;
  projectId: string | null;
  projectName: string | null;
  projectColor: string | null;
  /** null en las tareas sin proyecto. */
  projectStatus: ProjectLifecycleStatus | null;
  /** Lista del proyecto; null si la tarea no está en ninguna. */
  listId: string | null;
  listName: string | null;
  /** Tarea principal; null si no es una subtarea. */
  parentTaskId: string | null;
  parentTaskTitle: string | null;
  /** Siempre es 0 en una subtarea. */
  subtaskCount: number;
  completedSubtaskCount: number;
  /** Elementos de sus listas de verificación. */
  checklistItemCount: number;
  completedChecklistItemCount: number;
  /** Tareas sin terminar a las que espera. */
  openBlockerCount: number;
  createdById: string;
  /** Nombre o, si no lo tiene, correo de quien creó la tarea. */
  createdByName: string | null;
  /** Por nombre. En las tareas personales es su dueño. */
  assignees: TaskAssigneeResponse[];
  /** Campos personalizados que tienen valor, en el orden del proyecto. */
  customFields: CustomFieldValue[];
  createdAt: string;
  updatedAt: string;
  /** Lo agrega la web cuando el rol en el equipo o el estado del proyecto no permiten modificarla. */
  readOnly?: boolean;
}

export interface CreateTaskRequest {
  title: string;
  description: string | null;
  priority: TaskPriority;
  dueDate: string | null;
  projectId: string | null;
  /** Lista del proyecto. Con null, la tarea queda sin lista. */
  listId: string | null;
  /** Tarea principal. Con ella, el proyecto y la lista son los suyos y se envían como null. */
  parentTaskId: string | null;
  /** Grupo o estatus del proyecto. Sin ellos, la API elige el que corresponde. */
  status?: TaskCurrentStatus;
  statusId?: string;
  /** Sin ella, la API conserva a los responsables o usa los predeterminados. */
  assigneeIds?: string[];
  /** Los obligatorios no pueden faltar. */
  customFields?: CustomFieldValueRequest[];
}

export interface UpdateTaskRequest {
  title: string;
  description: string | null;
  priority: TaskPriority;
  dueDate: string | null;
  projectId: string | null;
  /** Lista del proyecto. Con null, la tarea queda sin lista. */
  listId: string | null;
  /** Tarea principal. Con ella, el proyecto y la lista son los suyos y se envían como null. */
  parentTaskId: string | null;
  /** Grupo o estatus del proyecto. Sin ellos, la API elige el que corresponde. */
  status?: TaskCurrentStatus;
  statusId?: string;
  /** Sin ella, la API conserva a los responsables o usa los predeterminados. */
  assigneeIds?: string[];
  /** Los que no se envían conservan su valor. Sin la lista, no se piden los obligatorios. */
  customFields?: CustomFieldValueRequest[];
}

/** Tarea que puede tener subtareas. */
export type ParentTask = Pick<
  TaskResponse,
  "id" | "title" | "projectId" | "projectName" | "listId" | "listName"
>;

/** Lleva solo uno: un estatus del proyecto o un grupo. */
export type ChangeTaskStatusRequest = { statusId: string } | { status: TaskCurrentStatus };

export interface GetTasksQuery {
  Page?: number;
  PageSize?: number;
  /** Grupo del estatus. */
  Status?: TaskCurrentStatus;
  /** Estatus de un proyecto. */
  StatusId?: string;
  Priority?: TaskPriority;
  /** Las de la persona de la sesión. No se combina con `AssigneeId` ni con `Unassigned`. */
  AssignedToMe?: boolean;
  /** Persona responsable. No se combina con `Unassigned`. */
  AssigneeId?: string;
  Unassigned?: boolean;
  /** Lista de un proyecto. No se combina con `WithoutList`. */
  ListId?: string;
  WithoutList?: boolean;
  /** Agrega las subtareas, que normalmente no aparecen. */
  IncludeSubtasks?: boolean;
  WithoutProject?: boolean;
  Search?: string;
  SortBy?: TaskAllowedSortFields;
  SortDirection?: "asc" | "desc";
}

export const ASSIGNED_TO_ME = "me";
export const UNASSIGNED = "none";

/** Filtros de la lista. La API filtra por proyecto con otra ruta, no con un parámetro. */
export interface TaskListQuery extends Omit<
  GetTasksQuery,
  | "AssignedToMe"
  | "AssigneeId"
  | "Unassigned"
  | "ListId"
  | "WithoutList"
  | "IncludeSubtasks"
  | "WithoutProject"
> {
  ProjectId?: string;
  /** `ASSIGNED_TO_ME`, `UNASSIGNED` o el identificador de una persona. */
  Assignee?: string;
  List?: ListFilterValue;
}

export function buildTaskQuery(query: GetTasksQuery = {}): string {
  const params = new URLSearchParams();
  if (query.Page !== undefined) params.set("Page", String(query.Page));
  if (query.PageSize !== undefined) params.set("PageSize", String(query.PageSize));
  if (query.Status !== undefined) params.set("Status", String(query.Status));
  if (query.StatusId) params.set("StatusId", query.StatusId);
  if (query.Priority !== undefined) params.set("Priority", String(query.Priority));
  if (query.AssignedToMe) params.set("AssignedToMe", "true");
  if (query.AssigneeId) params.set("AssigneeId", query.AssigneeId);
  if (query.Unassigned) params.set("Unassigned", "true");
  if (query.ListId) params.set("ListId", query.ListId);
  if (query.WithoutList) params.set("WithoutList", "true");
  if (query.IncludeSubtasks) params.set("IncludeSubtasks", "true");
  if (query.WithoutProject) params.set("WithoutProject", "true");
  if (query.Search) params.set("Search", query.Search);
  if (query.SortBy) params.set("SortBy", query.SortBy);
  if (query.SortDirection) params.set("SortDirection", query.SortDirection);
  const value = params.toString();
  return value ? `?${value}` : "";
}

export type TaskSearchParams = Record<string, string | string[] | undefined>;

/** Convierte los parámetros de la URL en una consulta válida, ignorando valores desconocidos. */
export function parseTaskQuery(params: TaskSearchParams): GetTasksQuery {
  const text = (key: string) => {
    const value = params[key];
    return typeof value === "string" ? value : undefined;
  };
  const oneOf = <T>(values: T[], value: unknown) => values.find((item) => item === value);

  const statusId = text("StatusId");
  const page = Number(text("Page"));

  return {
    Page: Number.isInteger(page) && page > 0 ? page : 1,
    PageSize: 10,
    Status: oneOf(taskBoardStatuses, Number(text("Status"))),
    StatusId: isGuid(statusId) ? statusId : undefined,
    Priority: oneOf(Object.values(TaskPriority) as TaskPriority[], Number(text("Priority"))),
    Search: text("Search"),
    SortBy:
      oneOf(Object.values(TaskAllowedSortFields), text("SortBy")) ??
      TaskAllowedSortFields.CreatedAt,
    SortDirection: text("SortDirection") === "desc" ? "desc" : "asc",
  };
}
