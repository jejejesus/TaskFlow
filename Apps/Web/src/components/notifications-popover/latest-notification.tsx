import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { Tick02Icon } from "@hugeicons/core-free-icons";
import LocalDateTime from "@/components/local-datetime";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useMarkAsRead } from "@/hooks/use-mark-as-read";
import type { NotificationItem } from "@/lib/api/notifications";
import { cn } from "@/lib/util/utils";

/** Versión compacta para la campana; si tiene destino, el texto completo es el enlace. */
export default function LatestNotification({
  notification,
  onMarked,
  onNavigate,
}: {
  notification: NotificationItem;
  onMarked: () => void;
  onNavigate: () => void;
}) {
  const { title, message, isRead, createdAt, link } = notification;
  const { pending, markAsRead } = useMarkAsRead(notification, onMarked);

  const content = (
    <>
      <span className={cn("text-sm", !isRead && "font-semibold")}>
        {title}
        {!isRead && <span className="sr-only"> (no leída)</span>}
      </span>
      <span className="line-clamp-2 wrap-anywhere">{message}</span>
      <span className="text-muted-foreground">
        <LocalDateTime value={createdAt} withTime />
      </span>
    </>
  );
  const contentClass = "flex min-w-0 flex-1 flex-col rounded-md p-2";

  return (
    <div className={cn("flex items-center gap-1 rounded-md pr-1", !isRead && "bg-primary/5")}>
      {link ? (
        <Link
          href={link.href}
          className={cn(
            contentClass,
            "outline-none hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring/30",
          )}
          onClick={() => {
            void markAsRead();
            onNavigate();
          }}
        >
          {content}
        </Link>
      ) : (
        <div className={contentClass}>{content}</div>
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
    </div>
  );
}
