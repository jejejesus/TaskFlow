"use client";

import { useState } from "react";
import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { Tick02Icon } from "@hugeicons/core-free-icons";
import { markNotificationAsRead } from "@/actions/notifications-actions";
import LocalDateTime from "@/components/local-datetime";
import { Badge } from "@/components/ui/badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { NotificationType, type NotificationItem } from "@/lib/api/notifications";
import { notificationTypeLabels } from "@/lib/util/constants";
import { cn } from "@/lib/util/utils";
import DeleteNotificationButton from "./delete-notification-button";

export default function NotificationCard({
  notification,
  onChanged,
}: {
  notification: NotificationItem;
  onChanged: () => void;
}) {
  const { type, title, message, actorName, isRead, createdAt, href } = notification;
  const [pending, setPending] = useState(false);

  async function markAsRead() {
    if (isRead || pending) return;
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
    onChanged();
  }

  return (
    <article
      className={cn(
        "flex flex-wrap items-center gap-x-4 gap-y-2 rounded-lg border p-3",
        !isRead && "border-primary/30 bg-primary/5",
      )}
    >
      <div className="flex min-w-56 flex-1 flex-col gap-1">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className={cn("text-sm", isRead ? "font-normal" : "font-semibold")}>{title}</h2>
          <Badge variant="outline">{notificationTypeLabels[type] ?? "Otra"}</Badge>
          {!isRead && <Badge>No leída</Badge>}
        </div>
        <p className="text-sm wrap-anywhere">{message}</p>
        <p className="text-xs text-muted-foreground">
          {actorName && `${actorName} · `}
          <LocalDateTime value={createdAt} withTime />
        </p>
      </div>
      <div className="flex items-center gap-1">
        {href && (
          <Link
            href={href}
            className={cn(buttonVariants({ variant: "outline" }))}
            onClick={() => void markAsRead()}
          >
            {type === NotificationType.TeamInvitation ? "Ver equipos" : "Ver proyecto"}
          </Link>
        )}
        {!isRead && (
          <Button
            variant="ghost"
            size="icon"
            disabled={pending}
            aria-label={`Marcar como leída: ${message}`}
            title="Marcar como leída"
            onClick={() => void markAsRead()}
          >
            {pending ? <Spinner /> : <HugeiconsIcon icon={Tick02Icon} strokeWidth={2} />}
          </Button>
        )}
        <DeleteNotificationButton notification={notification} onDeleted={onChanged} />
      </div>
    </article>
  );
}
