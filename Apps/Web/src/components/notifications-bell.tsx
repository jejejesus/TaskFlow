import { HugeiconsIcon } from "@hugeicons/react";
import { Notification01Icon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { cn } from "@/lib/util/utils";

/** Sin `unread`, porque se está cargando o falló, solo enlaza a la página. */
export default function NotificationsBell({ unread = 0 }: { unread?: number }) {
  const label = unread === 0 ? "Notificaciones" : `Notificaciones, ${unread} sin leer`;

  // Como en la barra lateral, <a> recarga el layout para que el contador coincida con la lista.
  return (
    <a
      href="/notifications"
      aria-label={label}
      title={label}
      className={cn(buttonVariants({ variant: "outline", size: "icon" }), "relative mx-4")}
    >
      <HugeiconsIcon icon={Notification01Icon} strokeWidth={2} className="size-4" />
      {unread > 0 && (
        <Badge className="absolute -top-2 -right-2 h-4 min-w-4 px-1 tabular-nums">
          {unread > 99 ? "99+" : unread}
        </Badge>
      )}
    </a>
  );
}
