"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { MENTION_SEARCH_MAX_LENGTH, type MentionSuggestionResponse } from "@/lib/api/mentions";
import { serverTeams } from "@/lib/api/server";
import { getUser } from "@/lib/api/users";

/** Integrantes que se pueden mencionar, sin quien busca: la API no notifica las menciones propias. */
export async function searchMentions(
  teamId: string,
  query: string,
): Promise<ActionResult<MentionSuggestionResponse[]>> {
  if (!isGuid(teamId)) return { ok: false, error: "El equipo no es válido." };
  if (typeof query !== "string" || query.length > MENTION_SEARCH_MAX_LENGTH) {
    return { ok: false, error: "La búsqueda no es válida." };
  }

  return toResult(async () => {
    const [suggestions, me] = await Promise.all([
      serverTeams.searchMentions(teamId, query),
      getUser.me().catch(() => null),
    ]);
    return suggestions.filter((suggestion) => suggestion.userId !== me?.id);
  });
}
