"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  DEPENDENCY_SEARCH_MAX_LENGTH,
  TaskDependencyType,
  type RelatedTaskResponse,
  type TaskDependencyResponse,
} from "@/lib/api/dependencies";
import { serverDependencies } from "@/lib/api/server";

const INVALID = { ok: false, error: "La dependencia no es válida." } as const;

/** Hasta 20 tareas con las que se puede relacionar, por título o identificador. */
export async function searchDependencyCandidates(
  taskId: string,
  search: string,
): Promise<ActionResult<RelatedTaskResponse[]>> {
  if (!isGuid(taskId)) return INVALID;
  if (typeof search !== "string" || search.length > DEPENDENCY_SEARCH_MAX_LENGTH) {
    return { ok: false, error: "La búsqueda no es válida." };
  }
  return toResult(() => serverDependencies.candidates(taskId, search));
}

export async function addDependency(
  taskId: string,
  type: TaskDependencyType,
  otherTaskId: string,
): Promise<ActionResult<TaskDependencyResponse>> {
  if (!isGuid(taskId) || !isGuid(otherTaskId) || !(type in TaskDependencyType)) return INVALID;
  return toResult(() => serverDependencies.add(taskId, type, otherTaskId));
}

export async function removeDependency(taskId: string, id: string): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id)) return INVALID;
  return toResult(() => serverDependencies.remove(taskId, id));
}
