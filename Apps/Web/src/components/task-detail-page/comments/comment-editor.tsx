"use client";

import { useRef, useState, type ClipboardEvent, type FormEvent, type KeyboardEvent } from "react";
import { flushSync } from "react-dom";
import { HugeiconsIcon } from "@hugeicons/react";
import { ImageAdd01Icon } from "@hugeicons/core-free-icons";
import { cn } from "cn";
import { saveComment } from "@/actions/comments-actions";
import Markdown from "@/components/markdown";
import MentionTextarea from "@/components/my-tasks-page/mentions/mention-textarea";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import UploadList from "@/components/upload-list";
import { useFileDrop } from "@/hooks/use-file-drop";
import { useRefreshHold } from "@/hooks/use-realtime";
import { useUploads } from "@/hooks/use-uploads";
import {
  COMMENT_IMAGE_TYPES,
  getCommentImageError,
  type CommentImageResponse,
} from "@/lib/api/attachments";
import { COMMENT_MAX_LENGTH, type CommentResponse } from "@/lib/api/comments";
import { toImageMarkdown } from "@/lib/util/stored-image";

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
  const fieldRef = useRef<HTMLTextAreaElement>(null);
  const imageInputRef = useRef<HTMLInputElement>(null);
  const { uploads, uploading, add, retry, remove } = useUploads<CommentImageResponse>({
    getUrl: () => `/api/tasks/${taskId}/images`,
    getError: getCommentImageError,
    onUploaded: (image, file) => insertImage(toImageMarkdown(image.url, file.name)),
  });
  const { dragging, dropProps } = useFileDrop(add, saving);
  const empty = body.trim() === "";
  useRefreshHold(comment !== undefined || !empty || uploading);

  /** Pone la imagen en su propia línea, donde está el cursor. */
  function insertImage(markdown: string) {
    const field = fieldRef.current;
    // En la vista previa no hay campo, así que va al final.
    const start = field?.selectionStart ?? body.length;
    const before = body.slice(0, start);
    const after = body.slice(field?.selectionEnd ?? body.length);
    const inserted = `${before && !before.endsWith("\n") ? "\n" : ""}${markdown}${after.startsWith("\n") ? "" : "\n"}`;
    if (before.length + inserted.length + after.length > COMMENT_MAX_LENGTH) {
      setError("La imagen no cabe: el comentario llegó al máximo de caracteres.");
      return;
    }
    flushSync(() => setBody(before + inserted + after));
    const caret = start + inserted.length;
    field?.setSelectionRange(caret, caret);
  }

  function handlePaste(event: ClipboardEvent) {
    const { files, types } = event.clipboardData;
    // Office copia el texto junto con una imagen de él; en ese caso se pega el texto.
    if (files.length === 0 || types.includes("text/plain")) return;
    event.preventDefault();
    add([...files]);
  }

  async function save() {
    if (saving || uploading || empty) return;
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
      className={cn(
        "flex min-w-0 flex-col gap-2 rounded-lg",
        dragging && "outline-2 outline-offset-4 outline-primary outline-dashed",
      )}
      {...dropProps}
    >
      <Tabs value={tab} onValueChange={(value) => setTab(String(value))}>
        <TabsList>
          <TabsTrigger value="write">Escribir</TabsTrigger>
          <TabsTrigger value="preview">Vista previa</TabsTrigger>
        </TabsList>
        <TabsContent value="write">
          <MentionTextarea
            aria-label={label}
            fieldRef={fieldRef}
            value={body}
            onValueChange={setBody}
            onPaste={handlePaste}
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
      <UploadList uploads={uploads} onRetry={retry} onRemove={remove} />
      {error && (
        <p role="alert" className="text-sm text-destructive">
          {error}
        </p>
      )}
      <div className="flex flex-wrap items-center justify-end gap-2">
        <Button
          type="button"
          variant="ghost"
          size="icon"
          aria-label="Agregar imágenes"
          title="Agregar imágenes"
          disabled={saving}
          onClick={() => imageInputRef.current?.click()}
        >
          <HugeiconsIcon icon={ImageAdd01Icon} strokeWidth={2} />
        </Button>
        <input
          ref={imageInputRef}
          type="file"
          multiple
          accept={COMMENT_IMAGE_TYPES.join(",")}
          aria-label="Imágenes para el comentario"
          hidden
          onChange={(event) => {
            add([...(event.target.files ?? [])]);
            // Permite volver a elegir el mismo archivo.
            event.target.value = "";
          }}
        />
        <span className="mr-auto text-xs text-muted-foreground">
          Acepta Markdown e imágenes de hasta 10 MB
        </span>
        {onCancel && (
          <Button type="button" variant="outline" disabled={saving} onClick={onCancel}>
            Cancelar
          </Button>
        )}
        <Button type="submit" disabled={saving || uploading || empty}>
          {saving && <Spinner />}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
