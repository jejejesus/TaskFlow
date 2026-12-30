import { useEffect, useState } from "react";
import { listCustomFields, previewTaskMove } from "@/actions/custom-fields-actions";
import type { CustomFieldResponse, TaskMovePreview } from "@/lib/api/custom-fields";

const CONNECTION_ERROR = { ok: false as const, error: "No se pudo conectar con el servidor." };

type LoadedFields = {
  projectId: string;
  fields: CustomFieldResponse[] | null;
  error: string | null;
};

/**
 * Campos personalizados del proyecto. `fields` es null sin proyecto, mientras cargan o si hubo un
 * error. Al cambiar `reloadKey` se vuelven a pedir.
 */
export function useCustomFields(projectId: string | null, reloadKey = 0) {
  const [loaded, setLoaded] = useState<LoadedFields | null>(null);

  useEffect(() => {
    if (!projectId) return;
    let ignore = false;

    void listCustomFields(projectId)
      .catch(() => CONNECTION_ERROR)
      .then((result) => {
        if (ignore) return;
        setLoaded({
          projectId,
          fields: result.ok ? result.data : null,
          error: result.ok ? null : result.error,
        });
      });

    return () => {
      ignore = true;
    };
  }, [projectId, reloadKey]);

  // Mientras llegan los de otro proyecto no se muestran los anteriores.
  if (!projectId || loaded?.projectId !== projectId) return { fields: null, error: null };
  return { fields: loaded.fields, error: loaded.error };
}

type LoadedPreview = { key: string; preview: TaskMovePreview | null; error: string | null };

/** Qué campos conserva o pierde la tarea al moverla. Sin `taskId`, no pide nada. */
export function useMovePreview(taskId: string | null, projectId: string | null) {
  const [loaded, setLoaded] = useState<LoadedPreview | null>(null);
  const key = `${taskId} ${projectId}`;

  useEffect(() => {
    if (!taskId) return;
    let ignore = false;

    void previewTaskMove(taskId, projectId)
      .catch(() => CONNECTION_ERROR)
      .then((result) => {
        if (ignore) return;
        setLoaded({
          key: `${taskId} ${projectId}`,
          preview: result.ok ? result.data : null,
          error: result.ok ? null : result.error,
        });
      });

    return () => {
      ignore = true;
    };
  }, [taskId, projectId]);

  if (!taskId) return { preview: null, error: null, loading: false };
  if (loaded?.key !== key) return { preview: null, error: null, loading: true };
  return { preview: loaded.preview, error: loaded.error, loading: false };
}
