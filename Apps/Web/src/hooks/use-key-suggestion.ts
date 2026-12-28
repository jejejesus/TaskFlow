import { useEffect, useState } from "react";
import { suggestProjectKey } from "@/actions/projects-actions";

const DELAY_MS = 400;

/**
 * Clave libre para un proyecto con ese nombre, que se pide al dejar de escribir. Es vacía sin
 * nombre o si no se pudo consultar; entonces la API la elige al crear el proyecto.
 */
export function useKeySuggestion(name: string, teamId: string | null, enabled: boolean): string {
  const [key, setKey] = useState("");
  const trimmedName = name.trim();
  const active = enabled && trimmedName !== "";

  useEffect(() => {
    if (!active) return;
    let ignore = false;

    const timeout = setTimeout(() => {
      void suggestProjectKey(trimmedName, teamId)
        .catch(() => null)
        .then((result) => {
          if (!ignore) setKey(result?.ok ? result.data : "");
        });
    }, DELAY_MS);

    return () => {
      ignore = true;
      clearTimeout(timeout);
    };
  }, [active, trimmedName, teamId]);

  return active ? key : "";
}
