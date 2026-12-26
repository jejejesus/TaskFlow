"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon } from "@hugeicons/core-free-icons";
import { deleteNotification } from "@/actions/notifications-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { NotificationResponse } from "@/lib/api/notifications";

export default function DeleteNotificationButton({
  notification,
  onDeleted,
}: {
  notification: NotificationResponse;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      <Button
        ref={triggerRef}
        variant="ghost"
        size="icon"
        aria-label={`Eliminar notificación: ${notification.message}`}
        title="Eliminar"
        onClick={() => setConfirmOpen(true)}
      >
        <HugeiconsIcon icon={Delete02Icon} strokeWidth={2} />
      </Button>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        title="¿Eliminar notificación?"
        description="Esta acción no se puede deshacer."
        confirmLabel="Eliminar"
        onConfirm={() => deleteNotification(notification.id)}
        onConfirmed={() => {
          toast.add({ title: "Notificación eliminada", type: "success" });
          onDeleted();
        }}
      />
    </>
  );
}
