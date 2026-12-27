"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Notification01Icon } from "@hugeicons/core-free-icons";
import { listLatestNotifications } from "@/actions/notifications-actions";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { useRealtimeReload } from "@/hooks/use-realtime";
import type { ActionResult } from "@/lib/api/action-result";
import type { LatestNotifications } from "@/lib/api/notifications";
import LatestNotificationsPanel from "./notifications-popover/latest-notifications-panel";

/**
 * Abre las notificaciones más recientes. `counter` falta si no se pudo cargar. Con `loading` no se
 * puede abrir, porque la campana definitiva la reemplaza y cerraría el Popover.
 */
export default function NotificationsBell({
  counter,
  loading = false,
}: {
  /** Un objeto nuevo en cada carga, para distinguirla aunque el número sea el mismo. */
  counter?: { unread: number };
  loading?: boolean;
}) {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [open, setOpen] = useState(false);
  const [latest, setLatest] = useState<ActionResult<LatestNotifications> | null>(null);
  // El que llega por tiempo real vale hasta que el servidor envía otro.
  const [live, setLive] = useState({ counter, unread: counter?.unread ?? 0 });
  if (live.counter !== counter) setLive({ counter, unread: counter?.unread ?? 0 });
  const { unread } = live;
  const label = unread === 0 ? "Notificaciones" : `Notificaciones, ${unread} sin leer`;

  // Sin `router.refresh()`, para no volver a pedir toda la página por cada notificación.
  useRealtimeReload(
    ({ type }) => type === "notifications" || type === "resync",
    async () => {
      const result = await listLatestNotifications().catch(() => null);
      if (!result?.ok) return;
      setLatest(result);
      setLive((current) => ({ ...current, unread: result.data.unread }));
    },
  );

  async function load() {
    const result = await listLatestNotifications().catch(() => ({
      ok: false as const,
      error: "No se pudo conectar con el servidor.",
    }));
    setLatest(result);
    // El contador viene del layout; al refrescar también se actualiza la página abierta.
    if (result.ok && result.data.unread !== unread) startTransition(() => router.refresh());
  }

  return (
    <Popover
      open={open}
      onOpenChange={(next) => {
        setOpen(next);
        if (next) void load();
      }}
    >
      <PopoverTrigger
        render={
          <Button
            variant="outline"
            size="icon"
            disabled={loading}
            aria-label={label}
            title={label}
            className="relative mx-4"
          />
        }
      >
        <HugeiconsIcon icon={Notification01Icon} strokeWidth={2} className="size-4" />
        {unread > 0 && (
          <Badge className="absolute -top-2 -right-2 h-4 min-w-4 px-1 tabular-nums">
            {unread > 99 ? "99+" : unread}
          </Badge>
        )}
      </PopoverTrigger>
      <PopoverContent align="end" className="w-88 max-w-[calc(100vw-2rem)]">
        <LatestNotificationsPanel
          latest={latest}
          onReload={() => void load()}
          onNavigate={() => setOpen(false)}
        />
      </PopoverContent>
    </Popover>
  );
}
