"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { serverTrash } from "@/lib/api/server";

const INVALID_TASK = { ok: false, error: "La tarea no es válida." } as const;

/** Cuántas tareas del proyecto están en la papelera. */
export async function countProjectTrash(projectId: string): Promise<ActionResult<number>> {
  if (!isGuid(projectId)) return { ok: false, error: "El proyecto no es válido." };
  return toResult(async () => {
    const page = await serverTrash.list({ ProjectId: projectId, PageSize: 1 });
    return page.totalCount;
  });
}

export async function restoreTask(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return INVALID_TASK;
  return toResult(() => serverTrash.restore(id));
}

export async function deleteTaskPermanently(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return INVALID_TASK;
  return toResult(() => serverTrash.remove(id));
}
