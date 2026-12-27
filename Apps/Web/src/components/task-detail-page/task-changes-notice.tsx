"use client";

import { useState } from "react";
import { checkTask } from "@/actions/tasks-actions";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { pageRefresh } from "@/lib/realtime";

/** Aparece si la tarea cambió mientras la persona escribe, que es cuando la página no se actualiza. */
export default function TaskChangesNotice({ taskId }: { taskId: string }) {
  const [loading, setLoading] = useState(false);

  async function show() {
    setLoading(true);
    // Si la tarea ya no está disponible, actualizar borraría lo que se está escribiendo.
    const result = await checkTask(taskId).catch(() => null);
    if (result?.ok) {
      pageRefresh.force();
      return;
    }

    setLoading(false);
    toast.add({
      title: "No se pudieron cargar los cambios",
      description: `${result?.error ?? "No se pudo conectar con el servidor."} Lo que escribiste sigue aquí para que lo copies.`,
      type: "error",
      priority: "high",
    });
  }

  return (
    <div
      role="status"
      className="sticky top-2 z-10 flex flex-wrap items-center justify-between gap-2 rounded-lg border bg-card px-3 py-2 text-sm shadow-sm"
    >
      <span>Hay cambios en esta tarea</span>
      <Button variant="outline" size="sm" disabled={loading} onClick={() => void show()}>
        {loading && <Spinner />}
        Ver cambios
      </Button>
    </div>
  );
}
