"use client";

import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { TickDouble02Icon } from "@hugeicons/core-free-icons";
import { markAllNotificationsAsRead } from "@/actions/notifications-actions";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";

export default function MarkAllReadButton({
  disabled,
  onMarked,
}: {
  disabled: boolean;
  onMarked: () => void;
}) {
  const [pending, setPending] = useState(false);

  async function handleClick() {
    setPending(true);
    const result = await markAllNotificationsAsRead().catch(() => null);
    setPending(false);
    if (!result?.ok) {
      toast.add({
        title: "No se pudieron marcar como leídas",
        description: result?.error ?? "No se pudo conectar con el servidor.",
        type: "error",
      });
      return;
    }
    onMarked();
  }

  return (
    <Button variant="outline" disabled={disabled || pending} onClick={() => void handleClick()}>
      {pending ? (
        <Spinner />
      ) : (
        <HugeiconsIcon icon={TickDouble02Icon} strokeWidth={2} data-icon="inline-start" />
      )}
      Marcar todas como leídas
    </Button>
  );
}
