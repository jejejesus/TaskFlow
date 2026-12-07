"use server";

import { ApiError } from "@/lib/api/helper";
import { serverApiFetch } from "@/lib/api/server";
import type { MentionSuggestionResponse } from "@/lib/api/mentions";

export type MentionActionResult<T> =
  | { success: true; data: T }
  | { success: false; error: string; status?: number };

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function errorResult(cause: unknown): MentionActionResult<never> {
  if (cause instanceof ApiError)
    return { success: false, error: cause.message, status: cause.status };
  return { success: false, error: "No se pudo buscar integrantes." };
}

export async function searchMentionsAction(
  teamId: string,
  query = "",
): Promise<MentionActionResult<MentionSuggestionResponse[]>> {
  if (typeof teamId !== "string" || !guidPattern.test(teamId)) {
    return { success: false, error: "El equipo indicado no es válido." };
  }
  if (typeof query !== "string" || query.length > 100) {
    return { success: false, error: "La búsqueda no es válida." };
  }

  try {
    const params = new URLSearchParams();
    if (query.trim()) params.set("query", query.trim());
    const value = params.toString();
    const data = await serverApiFetch<MentionSuggestionResponse[]>(
      `/teams/${encodeURIComponent(teamId)}/mentions/search${value ? `?${value}` : ""}`,
    );
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}
