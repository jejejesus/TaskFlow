import { useState } from "react";
import { markNotificationAsRead } from "@/actions/notifications-actions";
import { toast } from "@/components/ui/toast";
import type { NotificationResponse } from "@/lib/api/notifications";

/** Marca una notificación como leída y avisa si la API lo rechaza. */
export function useMarkAsRead(notification: NotificationResponse, onMarked: () => void) {
  const [pending, setPending] = useState(false);

  async function markAsRead() {
    if (notification.isRead || pending) return;
    setPending(true);
    const result = await markNotificationAsRead(notification.id).catch(() => null);
    setPending(false);
    if (!result?.ok) {
      toast.add({
        title: "No se pudo marcar como leída",
        description: result?.error ?? "No se pudo conectar con el servidor.",
        type: "error",
      });
      return;
    }
    onMarked();
  }

  return { pending, markAsRead };
}
