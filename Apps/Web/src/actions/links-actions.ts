"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { DEPENDENCY_SEARCH_MAX_LENGTH, type RelatedTaskResponse } from "@/lib/api/dependencies";
import { TaskLinkType, type TaskLinkResponse } from "@/lib/api/links";
import { serverLinks } from "@/lib/api/server";

const INVALID = { ok: false, error: "El vínculo no es válido." } as const;

/** Hasta 20 tareas que todavía no están vinculadas, por título o identificador. */
export async function searchLinkCandidates(
  taskId: string,
  search: string,
): Promise<ActionResult<RelatedTaskResponse[]>> {
  if (!isGuid(taskId)) return INVALID;
  if (typeof search !== "string" || search.length > DEPENDENCY_SEARCH_MAX_LENGTH) {
    return { ok: false, error: "La búsqueda no es válida." };
  }
  return toResult(() => serverLinks.candidates(taskId, search));
}

export async function addLink(
  taskId: string,
  type: TaskLinkType,
  otherTaskId: string,
): Promise<ActionResult<TaskLinkResponse>> {
  if (!isGuid(taskId) || !isGuid(otherTaskId) || !(type in TaskLinkType)) return INVALID;
  return toResult(() => serverLinks.add(taskId, type, otherTaskId));
}

export async function removeLink(taskId: string, id: string): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id)) return INVALID;
  return toResult(() => serverLinks.remove(taskId, id));
}
