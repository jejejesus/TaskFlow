import { useEffect, useState } from "react";
import { listProjectLists } from "@/actions/lists-actions";
import type { ProjectListResponse } from "@/lib/api/lists";

type Loaded = { projectId: string; lists: ProjectListResponse[] | null; error: string | null };

/**
 * Listas del proyecto. `lists` es null sin proyecto, mientras cargan o si hubo un error. Al
 * cambiar `reloadKey` se vuelven a pedir.
 */
export function useProjectLists(projectId: string | null | undefined, reloadKey = 0) {
  const [loaded, setLoaded] = useState<Loaded | null>(null);

  useEffect(() => {
    if (!projectId) return;
    let ignore = false;

    void listProjectLists(projectId)
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        setLoaded({
          projectId,
          lists: result.ok ? result.data : null,
          error: result.ok ? null : result.error,
        });
      });

    return () => {
      ignore = true;
    };
  }, [projectId, reloadKey]);

  // Mientras llegan las de otro proyecto no se muestran las anteriores.
  if (!projectId || loaded?.projectId !== projectId) return { lists: null, error: null };
  return { lists: loaded.lists, error: loaded.error };
}
