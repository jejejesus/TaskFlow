import { useEffect, useState } from "react";
import { searchMentions } from "@/actions/mentions-actions";
import type { ActionResult } from "@/lib/api/action-result";
import type { MentionSuggestionResponse } from "@/lib/api/mentions";

const SEARCH_DELAY_MS = 200;

type SuggestionsResult = ActionResult<MentionSuggestionResponse[]>;

/**
 * Busca integrantes mientras se escribe; `query` es null si no hay nada que buscar. Conserva el
 * último resultado durante la búsqueda siguiente, con `loading` en true, para que no parpadee.
 */
export function useMentionSuggestions(teamId: string | null, query: string | null) {
  const [latest, setLatest] = useState<{
    teamId: string;
    query: string;
    result: SuggestionsResult;
  } | null>(null);

  useEffect(() => {
    if (teamId === null || query === null) return;
    let ignore = false;

    const timeout = setTimeout(
      () => {
        void searchMentions(teamId, query)
          .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
          .then((result) => {
            if (!ignore) setLatest({ teamId, query, result });
          });
      },
      query ? SEARCH_DELAY_MS : 0,
    );

    return () => {
      ignore = true;
      clearTimeout(timeout);
    };
  }, [teamId, query]);

  const result = latest?.teamId === teamId ? latest.result : null;
  return {
    result,
    loading: query !== null && (result === null || latest?.query !== query),
  };
}
