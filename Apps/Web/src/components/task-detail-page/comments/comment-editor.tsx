"use client";

import { useState, type FormEvent, type KeyboardEvent } from "react";
import { saveComment } from "@/actions/comments-actions";
import Markdown from "@/components/markdown";
import MentionTextarea from "@/components/my-tasks-page/mentions/mention-textarea";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { COMMENT_MAX_LENGTH, type CommentResponse } from "@/lib/api/comments";

/** Crea un comentario o, con `comment`, lo edita. */
export default function CommentEditor({
  taskId,
  teamId,
  comment,
  label,
  submitLabel,
  onSaved,
  onCancel,
}: {
  taskId: string;
  teamId: string | null;
  comment?: CommentResponse;
  label: string;
  submitLabel: string;
  onSaved: (comment: CommentResponse) => void;
  onCancel?: () => void;
}) {
  const [tab, setTab] = useState("write");
  const [body, setBody] = useState(comment?.body ?? "");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const empty = body.trim() === "";

  async function save() {
    if (saving || empty) return;
    setSaving(true);
    setError(null);
    const result = await saveComment(taskId, comment?.id ?? null, body).catch(() => null);
    setSaving(false);
    if (!result?.ok) {
      setError(result?.error ?? "No se pudo conectar con el servidor.");
      return;
    }
    setBody("");
    setTab("write");
    onSaved(result.data);
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault();
    void save();
  }

  function handleKeyDown(event: KeyboardEvent) {
    if (event.key !== "Enter" || !(event.ctrlKey || event.metaKey)) return;
    event.preventDefault();
    void save();
  }

  return (
    <form
      aria-label={label}
      onSubmit={handleSubmit}
      onKeyDown={handleKeyDown}
      className="flex min-w-0 flex-col gap-2"
    >
      <Tabs value={tab} onValueChange={(value) => setTab(String(value))}>
        <TabsList>
          <TabsTrigger value="write">Escribir</TabsTrigger>
          <TabsTrigger value="preview">Vista previa</TabsTrigger>
        </TabsList>
        <TabsContent value="write">
          <MentionTextarea
            aria-label={label}
            value={body}
            onValueChange={setBody}
            teamId={teamId}
            maxLength={COMMENT_MAX_LENGTH}
            placeholder={
              teamId
                ? "Escribe un comentario. Usa @ para mencionar a alguien."
                : "Escribe un comentario."
            }
            className="max-h-96 min-h-24"
            disabled={saving}
            autoFocus={comment !== undefined}
          />
        </TabsContent>
        <TabsContent value="preview" className="min-h-24 min-w-0 rounded-md border px-3 py-2">
          {empty ? (
            <p className="text-sm text-muted-foreground">No hay nada que mostrar</p>
          ) : (
            <Markdown>{body}</Markdown>
          )}
        </TabsContent>
      </Tabs>
      {error && (
        <p role="alert" className="text-sm text-destructive">
          {error}
        </p>
      )}
      <div className="flex flex-wrap items-center justify-end gap-2">
        <span className="mr-auto text-xs text-muted-foreground">Acepta Markdown</span>
        {onCancel && (
          <Button type="button" variant="outline" disabled={saving} onClick={onCancel}>
            Cancelar
          </Button>
        )}
        <Button type="submit" disabled={saving || empty}>
          {saving && <Spinner />}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
