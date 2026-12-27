"use client";

import { startTransition, useState } from "react";
import { useRouter } from "next/navigation";
import { listComments } from "@/actions/comments-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import type { ActionResult } from "@/lib/api/action-result";
import type { CommentPageResponse, CommentResponse } from "@/lib/api/comments";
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

  async function load() {
    setLoading(true);
    const result = await listComments(taskId, page?.nextCursor ?? null).catch(() => ({
      ok: false as const,
      error: "No se pudo conectar con el servidor.",
    }));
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
    setPage(
      (current) =>
        current && {
          ...current,
          items: [comment, ...current.items],
          totalCount: current.totalCount + 1,
        },
    );
    // Quien comenta empieza a seguir la tarea.
    startTransition(() => router.refresh());
  }

  function handleChanged(comment: CommentResponse) {
    setPage(
      (current) =>
        current && {
          ...current,
          items: current.items.map((item) => (item.id === comment.id ? comment : item)),
        },
    );
  }

  function handleDeleted(id: string) {
    setPage(
      (current) =>
        current && {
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
