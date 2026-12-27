"use client";

import { HugeiconsIcon } from "@hugeicons/react";
import { Cancel01Icon, RefreshIcon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import type { Upload } from "@/hooks/use-uploads";

function getStatusText({ status, progress, error }: Upload): string {
  if (status === "error") return error ?? "No se pudo subir el archivo.";
  if (status === "waiting") return "En espera";
  return progress < 1 ? `Subiendo, ${Math.floor(progress * 100)} %` : "Procesando...";
}

/** Archivos que se están subiendo o que fallaron. */
export default function UploadList({
  uploads,
  onRetry,
  onRemove,
}: {
  uploads: Upload[];
  onRetry: (upload: Upload) => void;
  onRemove: (id: string) => void;
}) {
  if (uploads.length === 0) return null;

  return (
    <ul aria-label="Archivos en proceso" className="flex flex-col gap-2">
      {uploads.map((upload) => {
        const { id, file, status, progress, canRetry } = upload;
        const failed = status === "error";
        return (
          <li key={id} className="flex min-w-0 items-center gap-2 rounded-lg border px-3 py-2">
            <div className="flex min-w-0 flex-1 flex-col gap-1">
              <span className="truncate text-sm" title={file.name}>
                {file.name}
              </span>
              {!failed && (
                <div
                  role="progressbar"
                  aria-label={`Progreso de ${file.name}`}
                  aria-valuemin={0}
                  aria-valuemax={100}
                  aria-valuenow={Math.floor(progress * 100)}
                  className="h-1.5 overflow-hidden rounded-full bg-muted"
                >
                  <div
                    className="h-full rounded-full bg-primary transition-[width]"
                    style={{ width: `${progress * 100}%` }}
                  />
                </div>
              )}
              <span
                role={failed ? "alert" : undefined}
                className={failed ? "text-xs text-destructive" : "text-xs text-muted-foreground"}
              >
                {getStatusText(upload)}
              </span>
            </div>
            {failed && canRetry && (
              <Button
                type="button"
                variant="ghost"
                size="icon"
                aria-label={`Reintentar ${file.name}`}
                title="Reintentar"
                onClick={() => onRetry(upload)}
              >
                <HugeiconsIcon icon={RefreshIcon} strokeWidth={2} />
              </Button>
            )}
            <Button
              type="button"
              variant="ghost"
              size="icon"
              aria-label={failed ? `Quitar ${file.name}` : `Cancelar ${file.name}`}
              title={failed ? "Quitar" : "Cancelar"}
              onClick={() => onRemove(id)}
            >
              <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
            </Button>
          </li>
        );
      })}
    </ul>
  );
}
