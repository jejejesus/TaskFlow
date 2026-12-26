export type { PagedResponse } from "./helper";
export { ApiError } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export enum TaskCurrentStatus {
  Todo = 1,
  InProgress = 2,
  Done = 3,
}

/** Estatus que acepta la API, en el orden del tablero y del filtro. */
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

export interface TaskResponse {
  id: string;
  title: string;
  description: string | null;
  status: TaskCurrentStatus;
  priority: TaskPriority;
  dueDate: string | null;
  projectId: string | null;
  projectName: string | null;
  projectColor: string | null;
  createdById: string;
  /** Nombre o, si no lo tiene, correo de quien creó la tarea. */
  createdByName: string | null;
  createdAt: string;
  updatedAt: string;
  /** Lo agrega la web cuando el rol en el equipo no permite modificar la tarea. */
  readOnly?: boolean;
}

export interface CreateTaskRequest {
  title: string;
  description: string | null;
  priority: TaskPriority;
  dueDate: string | null;
  projectId: string | null;
}

export interface UpdateTaskRequest {
  title: string;
  description: string | null;
  priority: TaskPriority;
  dueDate: string | null;
  projectId: string | null;
}

export interface ChangeTaskStatusRequest {
  status: TaskCurrentStatus;
}

export interface GetTasksQuery {
  Page?: number;
  PageSize?: number;
  Status?: TaskCurrentStatus;
  Priority?: TaskPriority;
  Search?: string;
  SortBy?: TaskAllowedSortFields;
  SortDirection?: "asc" | "desc";
}

/** Filtros de la lista. La API filtra por proyecto con otra ruta, no con un parámetro. */
export interface TaskListQuery extends GetTasksQuery {
  ProjectId?: string;
}

export function buildTaskQuery(query: GetTasksQuery = {}): string {
  const params = new URLSearchParams();
  if (query.Page !== undefined) params.set("Page", String(query.Page));
  if (query.PageSize !== undefined) params.set("PageSize", String(query.PageSize));
  if (query.Status !== undefined) params.set("Status", String(query.Status));
  if (query.Priority !== undefined) params.set("Priority", String(query.Priority));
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

  const page = Number(text("Page"));

  return {
    Page: Number.isInteger(page) && page > 0 ? page : 1,
    PageSize: 10,
    Status: oneOf(taskBoardStatuses, Number(text("Status"))),
    Priority: oneOf(Object.values(TaskPriority) as TaskPriority[], Number(text("Priority"))),
    Search: text("Search"),
    SortBy:
      oneOf(Object.values(TaskAllowedSortFields), text("SortBy")) ??
      TaskAllowedSortFields.CreatedAt,
    SortDirection: text("SortDirection") === "desc" ? "desc" : "asc",
  };
}
