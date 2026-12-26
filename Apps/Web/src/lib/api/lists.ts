import { isGuid } from "./action-result";
import type { GetTasksQuery } from "./tasks";

export const LIST_NAME_MAX_LENGTH = 50;
export const MAX_LISTS_PER_PROJECT = 50;

/** Lista de un proyecto. La API las devuelve por posición. */
export interface ProjectListResponse {
  id: string;
  name: string;
  /** Lugar dentro del proyecto, desde 0. */
  position: number;
  taskCount: number;
}

export interface CreateProjectListRequest {
  name: string;
}

export interface UpdateProjectListRequest {
  name: string;
  position?: number;
}

export const WITHOUT_LIST = "none";

/** `WITHOUT_LIST` o el identificador de una lista. Sin él, se muestran todas las tareas. */
export type ListFilterValue = string | undefined;

/** Convierte el filtro en lo que espera la API. */
export function toListQuery(value: ListFilterValue): Pick<GetTasksQuery, "ListId" | "WithoutList"> {
  return value === WITHOUT_LIST ? { WithoutList: true } : { ListId: value };
}

/** Ignora los valores desconocidos, porque el filtro viene en la dirección de la página. */
export function parseListFilter(value: unknown): ListFilterValue {
  return value === WITHOUT_LIST || isGuid(value) ? value : undefined;
}
