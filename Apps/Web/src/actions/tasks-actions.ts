"use server";

import { serverTasks } from "@/lib/api/server";
import {
  ApiError,
  parseTaskQuery,
  type GetTasksQuery,
  type PagedResponse,
  type TaskResponse,
} from "@/lib/api/tasks";

export type ListMyTasksResult =
  | { ok: true; data: PagedResponse<TaskResponse> }
  | { ok: false; error: string };

/** Lista las tareas del usuario sin depender de los search params de la página. */
export async function listMyTasks(input: GetTasksQuery): Promise<ListMyTasksResult> {
  const query = parseTaskQuery({
    Page: input?.Page !== undefined ? String(input.Page) : undefined,
    PageSize: input?.PageSize !== undefined ? String(input.PageSize) : undefined,
    Status: input?.Status !== undefined ? String(input.Status) : undefined,
    Priority: input?.Priority !== undefined ? String(input.Priority) : undefined,
    Search: typeof input?.Search === "string" ? input.Search : undefined,
    SortBy: typeof input?.SortBy === "string" ? input.SortBy : undefined,
    SortDirection:
      input?.SortDirection === "desc" || input?.SortDirection === "asc"
        ? input.SortDirection
        : undefined,
  });

  try {
    const data = await serverTasks.list(query);
    return { ok: true, data };
  } catch (error) {
    return {
      ok: false,
      error: error instanceof ApiError ? error.message : "No se pudo conectar con el servidor.",
    };
  }
}
