"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { TaskHistoryPageResponse } from "@/lib/api/history";
import { serverHistory } from "@/lib/api/server";

/** Cambios anteriores a los de la respuesta que dio `cursor`. */
export async function listTaskHistory(
  taskId: string,
  cursor: string,
): Promise<ActionResult<TaskHistoryPageResponse>> {
  if (!isGuid(taskId) || typeof cursor !== "string") {
    return { ok: false, error: "La tarea no es válida." };
  }
  return toResult(() => serverHistory.list(taskId, cursor));
}
