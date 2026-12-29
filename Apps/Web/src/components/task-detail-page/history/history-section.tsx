"use client";

import { startTransition, useState } from "react";
import { useRouter } from "next/navigation";
import { listTaskHistory } from "@/actions/history-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import type { ActionResult } from "@/lib/api/action-result";
import type { TaskHistoryPageResponse } from "@/lib/api/history";
import HistoryEntry from "./history-entry";

/** Qué cambió en la tarea, con lo más reciente primero. */
export default function HistorySection({
  taskId,
  latest,
}: {
  taskId: string;
  /** Lo más reciente. Llega de nuevo cada vez que se actualiza la página. */
  latest: ActionResult<TaskHistoryPageResponse>;
}) {
  const router = useRouter();
  const [received, setReceived] = useState(latest);
  const [page, setPage] = useState(latest.ok ? latest.data : null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  if (latest !== received) {
    setReceived(latest);
    if (latest.ok) setPage((current) => merge(latest.data, current));
  }

  async function loadOlder(cursor: string) {
    setLoading(true);
    const result = await listTaskHistory(taskId, cursor).catch(() => ({
      ok: false as const,
      error: "No se pudo conectar con el servidor.",
    }));
    setLoading(false);
    setError(result.ok ? null : result.error);
    if (!result.ok) return;

    setPage((current) =>
      // Si mientras tanto se empezó de nuevo, estos ya no siguen a los que se ven.
      current?.nextCursor === cursor
        ? { ...result.data, items: [...current.items, ...result.data.items] }
        : current,
    );
  }

  const shownError = page ? error : latest.ok ? null : latest.error;
  const cursor = page?.nextCursor;

  return (
    <section aria-labelledby="task-history-title" className="flex min-w-0 flex-col gap-3">
      <h2 id="task-history-title" className="font-semibold">
        Historial
      </h2>
      {page &&
        (page.items.length > 0 ? (
          <ol className="flex flex-col gap-4">
            {page.items.map((entry) => (
              <HistoryEntry key={entry.id} entry={entry} />
            ))}
          </ol>
        ) : (
          <p className="text-sm text-muted-foreground">Sin cambios</p>
        ))}
      {shownError && (
        <Alert variant="destructive" className="max-w-md" role="alert">
          <AlertTitle>Error al cargar el historial</AlertTitle>
          <AlertDescription>{shownError}</AlertDescription>
        </Alert>
      )}
      {cursor ? (
        <Button
          variant="outline"
          className="self-start"
          disabled={loading}
          onClick={() => void loadOlder(cursor)}
        >
          {loading && <Spinner />}
          {error ? "Reintentar" : "Ver anteriores"}
        </Button>
      ) : (
        !page && (
          <Button
            variant="outline"
            className="self-start"
            onClick={() => startTransition(() => router.refresh())}
          >
            Reintentar
          </Button>
        )
      )}
    </section>
  );
}

/** Agrega lo nuevo a lo que ya se ve. Si quedó un hueco entre los dos, empieza de nuevo. */
function merge(
  latest: TaskHistoryPageResponse,
  current: TaskHistoryPageResponse | null,
): TaskHistoryPageResponse {
  const received = new Set(latest.items.map((entry) => entry.id));
  if (!current?.items.some((entry) => received.has(entry.id))) return latest;

  return {
    items: [...latest.items, ...current.items.filter((entry) => !received.has(entry.id))],
    nextCursor: current.nextCursor,
  };
}
