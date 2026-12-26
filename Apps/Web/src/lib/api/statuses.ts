import { isGuid } from "./action-result";
import { TaskCurrentStatus, taskBoardStatuses, type TaskResponse } from "./tasks";

export const STATUS_NAME_MAX_LENGTH = 50;
export const MAX_STATUSES_PER_PROJECT = 20;

/** Estatus de un proyecto, ordenados por la API según su grupo y posición. */
export interface ProjectStatusResponse {
  id: string;
  name: string;
  color: string;
  group: TaskCurrentStatus;
  /** Lugar dentro de su grupo, desde 0. */
  position: number;
  taskCount: number;
}

export interface CreateProjectStatusRequest {
  name: string;
  color: string;
  group: TaskCurrentStatus;
}

export interface UpdateProjectStatusRequest {
  name: string;
  color: string;
  position?: number;
}

/**
 * Estatus que se puede elegir. `value` es el id del estatus del proyecto o, cuando no hay un
 * proyecto, el número del grupo.
 */
export interface StatusOption {
  value: string;
  name: string;
  color: string;
  group: TaskCurrentStatus;
}

/** Mismos nombres y colores que usa la API en las tareas sin proyecto. */
export const groupStatusOptions: StatusOption[] = [
  { group: TaskCurrentStatus.Todo, name: "Pendiente", color: "#F59E0B" },
  { group: TaskCurrentStatus.InProgress, name: "En progreso", color: "#3B82F6" },
  { group: TaskCurrentStatus.Done, name: "Completada", color: "#10B981" },
].map((option) => ({ ...option, value: String(option.group) }));

export function toStatusOption({ id, name, color, group }: ProjectStatusResponse): StatusOption {
  return { value: id, name, color, group };
}

export function getTaskStatus(task: TaskResponse): StatusOption {
  return {
    value: task.statusId ?? String(task.status),
    name: task.statusName,
    color: task.statusColor,
    group: task.status,
  };
}

/** Indica si la tarea ya está en ese estatus o, si la opción es un grupo, en ese grupo. */
export function hasStatus(task: TaskResponse, option: StatusOption): boolean {
  return option.value === task.statusId || option.value === String(task.status);
}

/** Muestra el cambio antes de que la API responda. */
export function withStatus(task: TaskResponse, option: StatusOption): TaskResponse {
  return {
    ...task,
    status: option.group,
    statusId: isGuid(option.value) ? option.value : task.statusId,
    statusName: option.name,
    statusColor: option.color,
  };
}

/**
 * Estatus que recibirá una tarea al cambiar de proyecto. Sigue la misma regla que la API: el
 * mismo, el del mismo nombre en su grupo, el primero del grupo o el primero pendiente.
 */
export function findEquivalentStatus(
  options: StatusOption[],
  current: Pick<StatusOption, "value" | "name" | "group">,
): StatusOption | undefined {
  const name = current.name.toUpperCase();
  const group = options.filter((option) => option.group === current.group);
  return (
    options.find((option) => option.value === current.value) ??
    group.find((option) => option.name.toUpperCase() === name) ??
    group[0] ??
    options[0]
  );
}

export type StatusValueRequest = { statusId: string } | { status: TaskCurrentStatus };

/** Convierte el valor de una opción en lo que espera la API, o null si no es válido. */
export function toStatusRequest(value: unknown): StatusValueRequest | null {
  if (isGuid(value)) return { statusId: value };
  const status = taskBoardStatuses.find((group) => String(group) === value);
  return status === undefined ? null : { status };
}
