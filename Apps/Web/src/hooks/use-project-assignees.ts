import { useEffect, useState } from "react";
import { listProjectAssignees } from "@/actions/assignees-actions";
import type { ProjectAssignees } from "@/lib/api/assignees";

type Loaded = { projectId: string; data: ProjectAssignees | null; error: string | null };

/**
 * Personas asignables del proyecto. `data` es null sin proyecto, mientras cargan o si hubo un
 * error. Al cambiar `reloadKey` se vuelven a pedir.
 */
export function useProjectAssignees(projectId: string | null | undefined, reloadKey = 0) {
  const [loaded, setLoaded] = useState<Loaded | null>(null);

  useEffect(() => {
    if (!projectId) return;
    let ignore = false;

    void listProjectAssignees(projectId)
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        setLoaded({
          projectId,
          data: result.ok ? result.data : null,
          error: result.ok ? null : result.error,
        });
      });

    return () => {
      ignore = true;
    };
  }, [projectId, reloadKey]);

  // Mientras llegan las de otro proyecto no se muestran las anteriores.
  if (!projectId || loaded?.projectId !== projectId) return { data: null, error: null };
  return { data: loaded.data, error: loaded.error };
}
