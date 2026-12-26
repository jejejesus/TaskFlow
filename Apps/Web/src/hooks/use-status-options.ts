import { useEffect, useState } from "react";
import { listProjectStatuses } from "@/actions/statuses-actions";
import { groupStatusOptions, toStatusOption, type StatusOption } from "@/lib/api/statuses";

type Loaded = { projectId: string; options: StatusOption[] | null; error: string | null };

/**
 * Estatus del proyecto o, sin proyecto, los tres grupos. `options` es null mientras cargan o si
 * hubo un error. Al cambiar `reloadKey` se vuelven a pedir.
 */
export function useStatusOptions(projectId: string | null | undefined, reloadKey = 0) {
  const [loaded, setLoaded] = useState<Loaded | null>(null);

  useEffect(() => {
    if (!projectId) return;
    let ignore = false;

    void listProjectStatuses(projectId)
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        setLoaded({
          projectId,
          options: result.ok ? result.data.map(toStatusOption) : null,
          error: result.ok ? null : result.error,
        });
      });

    return () => {
      ignore = true;
    };
  }, [projectId, reloadKey]);

  if (!projectId) return { options: groupStatusOptions, error: null };
  // Mientras llegan los de otro proyecto no se muestran los anteriores.
  if (loaded?.projectId !== projectId) return { options: null, error: null };
  return { options: loaded.options, error: loaded.error };
}
