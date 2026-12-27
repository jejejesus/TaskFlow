"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Attachment01Icon } from "@hugeicons/core-free-icons";
import { cn } from "cn";
import { listAttachments } from "@/actions/attachments-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import UploadList from "@/components/upload-list";
import { useFileDrop } from "@/hooks/use-file-drop";
import { useRealtimeReload } from "@/hooks/use-realtime";
import { useUploads } from "@/hooks/use-uploads";
import type { ActionResult } from "@/lib/api/action-result";
import {
  ATTACHMENT_EXTENSIONS,
  getAttachmentError,
  type AttachmentResponse,
} from "@/lib/api/attachments";
import { affectsEverything } from "@/lib/realtime";
import AttachmentItem from "./attachment-item";

/** Archivos de una tarea. Se eligen o se arrastran a la sección. */
export default function AttachmentsSection({
  taskId,
  readOnly,
  initial,
}: {
  taskId: string;
  readOnly: boolean;
  initial: ActionResult<AttachmentResponse[]>;
}) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [attachments, setAttachments] = useState(initial.ok ? initial.data : null);
  const [error, setError] = useState(initial.ok ? null : initial.error);
  const [loading, setLoading] = useState(false);
  const ownChanges = useRef(0);
  const { uploads, add, retry, remove } = useUploads<AttachmentResponse>({
    getUrl: (file) => `/api/tasks/${taskId}/attachments?name=${encodeURIComponent(file.name)}`,
    getError: getAttachmentError,
    onUploaded: (attachment) => {
      ownChanges.current += 1;
      // Pudo llegar antes por tiempo real.
      setAttachments(
        (current) =>
          current && [...current.filter((item) => item.id !== attachment.id), attachment],
      );
    },
  });
  const canUpload = !readOnly && attachments !== null;
  const { dragging, dropProps } = useFileDrop(add, !canUpload);

  useRealtimeReload(
    (event) =>
      affectsEverything(event) || (event.type === "attachments" && event.taskId === taskId),
    () => void refresh(),
  );

  /** Trae los cambios de otras personas. Si falla, se conserva lo que ya se ve. */
  async function refresh() {
    if (attachments === null) return;
    let changes: number;
    let result: ActionResult<AttachmentResponse[]> | null;
    do {
      // Una respuesta anterior a un cambio propio lo desharía en pantalla.
      changes = ownChanges.current;
      result = await listAttachments(taskId).catch(() => null);
    } while (changes !== ownChanges.current);
    if (result?.ok) setAttachments(result.data);
  }

  async function load() {
    setLoading(true);
    const result = await listAttachments(taskId).catch(() => ({
      ok: false as const,
      error: "No se pudo conectar con el servidor.",
    }));
    setLoading(false);
    setError(result.ok ? null : result.error);
    if (result.ok) setAttachments(result.data);
  }

  return (
    <section
      aria-labelledby="task-attachments-title"
      className={cn(
        "flex min-w-0 flex-col gap-2 rounded-lg",
        dragging && "outline-2 outline-offset-4 outline-primary outline-dashed",
      )}
      {...dropProps}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="task-attachments-title" className="font-semibold">
          Archivos
          {attachments && attachments.length > 0 && (
            <span className="ml-1.5 font-normal text-muted-foreground">{attachments.length}</span>
          )}
        </h2>
        {canUpload && (
          <Button variant="outline" onClick={() => inputRef.current?.click()}>
            <HugeiconsIcon icon={Attachment01Icon} strokeWidth={2} data-icon="inline-start" />
            Adjuntar archivos
          </Button>
        )}
      </div>
      {error && (
        <>
          <Alert variant="destructive" className="max-w-md" role="alert">
            <AlertTitle>Error al cargar los archivos</AlertTitle>
            <AlertDescription>{error}</AlertDescription>
          </Alert>
          <Button
            variant="outline"
            className="self-start"
            disabled={loading}
            onClick={() => void load()}
          >
            {loading && <Spinner />}
            Reintentar
          </Button>
        </>
      )}
      {attachments && attachments.length > 0 && (
        <ul aria-label="Archivos adjuntos" className="divide-y rounded-lg border">
          {attachments.map((attachment) => (
            <AttachmentItem
              key={attachment.id}
              attachment={attachment}
              onDeleted={() => {
                ownChanges.current += 1;
                setAttachments(
                  (current) => current && current.filter((item) => item.id !== attachment.id),
                );
              }}
            />
          ))}
        </ul>
      )}
      {attachments?.length === 0 && uploads.length === 0 && (
        <p className="text-sm text-muted-foreground">Sin archivos</p>
      )}
      <UploadList uploads={uploads} onRetry={retry} onRemove={remove} />
      {canUpload && (
        <>
          <p className="text-xs text-muted-foreground">
            También puedes arrastrarlos aquí. Hasta 10 MB cada uno y 20 por tarea.
          </p>
          <input
            ref={inputRef}
            type="file"
            multiple
            accept={ATTACHMENT_EXTENSIONS.join(",")}
            aria-label="Archivos para adjuntar"
            hidden
            onChange={(event) => {
              add([...(event.target.files ?? [])]);
              // Permite volver a elegir el mismo archivo.
              event.target.value = "";
            }}
          />
        </>
      )}
    </section>
  );
}
