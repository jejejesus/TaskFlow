"use client";

import { startTransition, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { listComments } from "@/actions/comments-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useRealtimeReload } from "@/hooks/use-realtime";
import type { ActionResult } from "@/lib/api/action-result";
import type { CommentPageResponse, CommentResponse } from "@/lib/api/comments";
import { affectsEverything } from "@/lib/realtime";
import CommentEditor from "./comment-editor";
import CommentItem from "./comment-item";

/** Conversación de una tarea, con lo más reciente al final. */
export default function CommentsSection({
  taskId,
  teamId,
  readOnly,
  initial,
}: {
  taskId: string;
  /** Equipo cuyos integrantes se pueden mencionar; null si no hay. */
  teamId: string | null;
  readOnly: boolean;
  initial: ActionResult<CommentPageResponse>;
}) {
  const router = useRouter();
  const [page, setPage] = useState(initial.ok ? initial.data : null);
  const [error, setError] = useState(initial.ok ? null : initial.error);
  const [loading, setLoading] = useState(false);
  const ownChanges = useRef(0);
  const editingIds = useRef(new Set<string>());

  useRealtimeReload(
    (event) => affectsEverything(event) || (event.type === "comments" && event.taskId === taskId),
    () => void refresh(),
  );

  /** Trae los cambios de otras personas. Si falla, se conserva lo que ya se ve. */
  async function refresh() {
    if (!page) return;
    // Se piden tantos como se ven, porque también pudo cambiar uno antiguo.
    const oldest = page.items.at(-1)?.createdAt;
    let changes: number;
    let latest: CommentPageResponse | null;
    do {
      // Una respuesta anterior a un cambio propio lo desharía en pantalla.
      changes = ownChanges.current;
      latest = await listCommentsSince(taskId, oldest);
    } while (changes !== ownChanges.current);

    if (latest) setPage((current) => keepEditing(latest, current, editingIds.current));
  }

  function handleEditingChange(id: string, editing: boolean) {
    if (editing) {
      editingIds.current.add(id);
    } else {
      editingIds.current.delete(id);
      // Lo quita si otra persona lo eliminó mientras se editaba.
      void refresh();
    }
  }

  async function load() {
    setLoading(true);
    ownChanges.current += 1;
    const result = await listComments(taskId, page?.nextCursor ?? null).catch(() => ({
      ok: false as const,
      error: "No se pudo conectar con el servidor.",
    }));
    ownChanges.current += 1;
    setLoading(false);
    if (!result.ok) {
      setError(result.error);
      return;
    }
    setError(null);
    setPage((current) => {
      const shown = new Set(current?.items.map((comment) => comment.id));
      return {
        ...result.data,
        items: [
          ...(current?.items ?? []),
          ...result.data.items.filter((comment) => !shown.has(comment.id)),
        ],
      };
    });
  }

  function handleCreated(comment: CommentResponse) {
    ownChanges.current += 1;
    setPage((current) =>
      // Pudo llegar antes por tiempo real.
      !current || current.items.some((item) => item.id === comment.id)
        ? current
        : {
            ...current,
            items: [comment, ...current.items],
            totalCount: current.totalCount + 1,
          },
    );
    // Quien comenta empieza a seguir la tarea.
    startTransition(() => router.refresh());
  }

  function handleChanged(comment: CommentResponse) {
    ownChanges.current += 1;
    setPage(
      (current) =>
        current && {
          ...current,
          items: current.items.map((item) => (item.id === comment.id ? comment : item)),
        },
    );
  }

  function handleDeleted(id: string) {
    ownChanges.current += 1;
    setPage((current) =>
      !current?.items.some((item) => item.id === id)
        ? current
        : {
            ...current,
            items: current.items.filter((item) => item.id !== id),
            totalCount: current.totalCount - 1,
          },
    );
  }

  return (
    <section aria-labelledby="task-comments-title" className="flex min-w-0 flex-col gap-3">
      <h2 id="task-comments-title" className="font-semibold">
        Comentarios
        {page && page.totalCount > 0 && (
          <span className="ml-1.5 font-normal text-muted-foreground">{page.totalCount}</span>
        )}
      </h2>
      {error && (
        <Alert variant="destructive" className="max-w-md" role="alert">
          <AlertTitle>Error al cargar los comentarios</AlertTitle>
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}
      {(error || page?.nextCursor) && (
        <Button
          variant="outline"
          className="self-start"
          disabled={loading}
          onClick={() => void load()}
        >
          {loading && <Spinner />}
          {error ? "Reintentar" : "Ver anteriores"}
        </Button>
      )}
      {page && (
        <>
          {page.items.length > 0 ? (
            <ol className="flex flex-col gap-3">
              {page.items.toReversed().map((comment) => (
                <li key={comment.id}>
                  <CommentItem
                    comment={comment}
                    teamId={teamId}
                    readOnly={readOnly}
                    onEditingChange={(editing) => handleEditingChange(comment.id, editing)}
                    onChanged={handleChanged}
                    onDeleted={() => handleDeleted(comment.id)}
                  />
                </li>
              ))}
            </ol>
          ) : (
            !page.nextCursor && <p className="text-sm text-muted-foreground">Sin comentarios</p>
          )}
          {!readOnly && (
            <CommentEditor
              taskId={taskId}
              teamId={teamId}
              label="Nuevo comentario"
              submitLabel="Comentar"
              onSaved={handleCreated}
            />
          )}
        </>
      )}
    </section>
  );
}

/** Los comentarios más recientes, al menos hasta `oldest`. Devuelve null si no se pudieron pedir. */
async function listCommentsSince(
  taskId: string,
  oldest: string | undefined,
): Promise<CommentPageResponse | null> {
  const items: CommentResponse[] = [];
  let cursor: string | null = null;

  while (true) {
    const result: ActionResult<CommentPageResponse> | null = await listComments(
      taskId,
      cursor,
    ).catch(() => null);
    if (!result?.ok) return null;

    items.push(...result.data.items);
    cursor = result.data.nextCursor;
    const last = items.at(-1);
    if (!cursor || !oldest || !last || new Date(last.createdAt) <= new Date(oldest)) {
      return { ...result.data, items };
    }
  }
}

/** Conserva un comentario que se está editando aunque otra persona lo haya eliminado. */
function keepEditing(
  latest: CommentPageResponse,
  current: CommentPageResponse | null,
  editingIds: Set<string>,
): CommentPageResponse {
  const received = new Set(latest.items.map((comment) => comment.id));
  const kept = (current?.items ?? []).filter(
    (comment) => editingIds.has(comment.id) && !received.has(comment.id),
  );
  if (kept.length === 0) return latest;

  return {
    ...latest,
    items: [...latest.items, ...kept].sort((a, b) => b.createdAt.localeCompare(a.createdAt)),
  };
}
