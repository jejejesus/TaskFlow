import Link from "next/link";
import MarkAllReadButton from "@/components/notifications-page/mark-all-read-button";
import NotificationsEmpty from "@/components/notifications-page/notifications-empty";
import { Button, buttonVariants } from "@/components/ui/button";
import { PopoverTitle } from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import type { ActionResult } from "@/lib/api/action-result";
import type { LatestNotifications } from "@/lib/api/notifications";
import { cn } from "@/lib/util/utils";
import LatestNotification from "./latest-notification";

export default function LatestNotificationsPanel({
  latest,
  onReload,
  onNavigate,
}: {
  /** `null` mientras se cargan por primera vez. */
  latest: ActionResult<LatestNotifications> | null;
  onReload: () => void;
  onNavigate: () => void;
}) {
  return (
    <>
      <div className="flex min-h-7 items-center flex-wrap justify-between gap-2">
        <PopoverTitle>Notificaciones</PopoverTitle>
        {latest?.ok && latest.data.unread > 0 && (
          <MarkAllReadButton disabled={false} onMarked={onReload} />
        )}
      </div>

      {latest === null ? (
        <div className="flex justify-center p-6">
          <Spinner aria-label="Cargando notificaciones" />
        </div>
      ) : !latest.ok ? (
        <div className="flex flex-col items-start gap-2">
          <p role="alert" className="text-destructive">
            {latest.error}
          </p>
          <Button variant="outline" onClick={onReload}>
            Reintentar
          </Button>
        </div>
      ) : latest.data.items.length === 0 ? (
        <NotificationsEmpty />
      ) : (
        <ul className="-mx-1 flex max-h-[60dvh] flex-col gap-1 overflow-y-auto px-1">
          {latest.data.items.map((notification) => (
            <li key={notification.id}>
              <LatestNotification
                notification={notification}
                onMarked={onReload}
                onNavigate={onNavigate}
              />
            </li>
          ))}
        </ul>
      )}

      <Link
        href="/notifications"
        className={cn(buttonVariants({ variant: "outline" }), "w-full")}
        onClick={onNavigate}
      >
        Ver todas
      </Link>
    </>
  );
}
