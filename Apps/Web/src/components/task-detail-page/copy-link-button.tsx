"use client";

import { HugeiconsIcon } from "@hugeicons/react";
import { Link01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";

export default function CopyLinkButton({ path }: { path: string }) {
  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(new URL(path, window.location.origin).href);
      toast.add({ title: "Enlace copiado", type: "success" });
    } catch {
      // El navegador solo permite copiar con HTTPS o en localhost, y la persona puede negarlo.
      toast.add({
        title: "No se pudo copiar el enlace",
        description: "Cópialo desde la barra de direcciones.",
        type: "error",
      });
    }
  }

  return (
    <Button variant="outline" onClick={() => void handleCopy()}>
      <HugeiconsIcon icon={Link01Icon} strokeWidth={2} data-icon="inline-start" />
      Copiar enlace
    </Button>
  );
}
