import type { TaskCurrentStatus } from "./tasks";

export const DEPENDENCY_SEARCH_MAX_LENGTH = 200;

/** Una dependencia, vista desde la tarea que se consulta. */
export enum TaskDependencyType {
  WaitsFor = 1,
  Blocks = 2,
}

export const dependencyTypeLabels: Record<TaskDependencyType, string> = {
  [TaskDependencyType.WaitsFor]: "Espera a",
  [TaskDependencyType.Blocks]: "Bloquea a",
};

export interface RelatedTaskResponse {
  id: string;
  /** null en las tareas sin proyecto. */
  identifier: string | null;
  title: string;
  /** Grupo del estatus. */
  status: TaskCurrentStatus;
  statusName: string;
  statusColor: string;
  projectName: string | null;
  projectColor: string | null;
  /** null si no es una subtarea. */
  parentTaskTitle: string | null;
}

export interface TaskDependencyResponse {
  id: string;
  type: TaskDependencyType;
  /** La otra tarea. */
  task: RelatedTaskResponse;
}
