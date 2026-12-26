"use client";

import { useEffect, useState } from "react";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { getInitials } from "@/lib/util/initials";

/** Muestra la foto cuando se deja de escribir su dirección, o las iniciales si no carga. */
export default function ProfilePhotoPreview({ url, name }: { url: string; name: string }) {
  const [previewUrl, setPreviewUrl] = useState(url);
  const [failedUrl, setFailedUrl] = useState<string | null>(null);

  useEffect(() => {
    const timeout = setTimeout(() => setPreviewUrl(url), 500);
    return () => clearTimeout(timeout);
  }, [url]);

  return (
    <div className="flex items-center gap-3">
      <Avatar className="size-16">
        {previewUrl && (
          <AvatarImage
            src={previewUrl}
            alt="Vista previa de la foto"
            onLoadingStatusChange={(status) => {
              if (status === "error") setFailedUrl(previewUrl);
              else if (status === "loaded") setFailedUrl(null);
            }}
          />
        )}
        <AvatarFallback className="text-xl">{getInitials(name)}</AvatarFallback>
      </Avatar>
      <p role="status" className="text-xs/relaxed text-muted-foreground">
        {previewUrl && previewUrl === url && failedUrl === url
          ? "No se pudo cargar la foto. Revisa la dirección."
          : ""}
      </p>
    </div>
  );
}
