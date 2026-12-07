"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  ArrowRight01Icon,
  Notification01Icon,
  NotificationBlock01Icon,
  Settings01Icon,
  Tick02Icon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { LocalDateTime } from "@/components/local-date-time";
import { NotificationIcon } from "@/components/notifications/notification-icon";
import {
  markAllNotificationsReadAction,
  markNotificationReadAction,
} from "@/actions/notification-actions";
import {
  notificationsApi,
  type NotificationResponse,
} from "@/lib/api/notifications";

function notificationHref(notification: NotificationResponse): string {
  if (notification.projectId) return `/projects/${notification.projectId}?view=list`;
  if (notification.teamId) return `/teams/${notification.teamId}`;
  return "/notifications";
}

export function NotificationMenu() {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [unread, setUnread] = useState<number | null>(null);
  const [items, setItems] = useState<NotificationResponse[] | null>(null);
  const [loading, setLoading] = useState(false);
  const [markingAll, setMarkingAll] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    const load = async () => {
      try {
        const result = await notificationsApi.unreadCount();
        if (active) setUnread(result.count);
      } catch {
        // El indicador es secundario: no interrumpimos la navegación por un fallo.
      }
    };
    void load();
    const interval = window.setInterval(load, 60_000);
    window.addEventListener("notifications:changed", load);
    return () => {
      active = false;
      window.clearInterval(interval);
      window.removeEventListener("notifications:changed", load);
    };
  }, []);

  useEffect(() => {
    if (!open) return;
    let active = true;
    setLoading(true);
    setError(null);
    notificationsApi
      .list({ Page: 1, PageSize: 5 })
      .then((result) => {
        if (!active) return;
        setItems(result.items);
      })
      .catch(() => {
        if (active) setError("No se pudieron cargar las notificaciones.");
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [open]);

  async function markAllAsRead() {
    if (markingAll) return;
    setMarkingAll(true);
    try {
      const result = await markAllNotificationsReadAction();
      if (!result.success) {
        toast.add({
          title: "No se pudieron marcar como leídas",
          description: result.error,
          type: "error",
        });
        return;
      }
      setItems((current) => (current ? current.map((item) => ({ ...item, isRead: true })) : current));
      setUnread(0);
      toast.add({ title: "Notificaciones marcadas como leídas", type: "success" });
      router.refresh();
    } catch {
      toast.add({ title: "No se pudieron marcar como leídas", type: "error" });
    } finally {
      setMarkingAll(false);
    }
  }

  async function openNotification(notification: NotificationResponse) {
    if (!notification.isRead) {
      try {
        const result = await markNotificationReadAction(notification.id);
        if (result.success) {
          setItems((current) =>
            current
              ? current.map((item) =>
                  item.id === notification.id ? { ...item, isRead: true } : item,
                )
              : current,
          );
          setUnread((current) => Math.max(0, (current ?? 1) - 1));
        }
      } catch {
        // Navegar sigue siendo útil aunque no se haya podido marcar como leída.
      }
    }
    setOpen(false);
    router.push(notificationHref(notification));
  }

  const hasUnread = Boolean(unread && unread > 0);
  const unreadLabel = unread && unread > 99 ? "99+" : unread;

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <div className="relative">
        <PopoverTrigger
          render={
            <Button
              variant="ghost"
              size="icon"
              aria-label={
                hasUnread ? `Notificaciones (${unread} sin leer)` : "Notificaciones"
              }
            >
              <HugeiconsIcon icon={Notification01Icon} strokeWidth={2} />
            </Button>
          }
        />
        {hasUnread && (
          <span
            aria-hidden="true"
            className="pointer-events-none absolute -top-1 -right-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-destructive px-1 text-[10px] leading-none font-semibold text-white"
          >
            {unreadLabel}
          </span>
        )}
      </div>

      <PopoverContent align="end" className="w-80 max-w-[calc(100vw-2rem)] p-0">
        <div className="flex items-center justify-between gap-2 border-b px-3 py-2">
          <div>
            <p className="text-sm font-medium">Notificaciones</p>
            <p className="text-xs text-muted-foreground">
              {hasUnread ? `${unread} sin leer` : "Estás al día"}
            </p>
          </div>
          <Button
            variant="ghost"
            size="sm"
            onClick={markAllAsRead}
            disabled={markingAll || !hasUnread}
          >
            {markingAll ? <Spinner /> : <HugeiconsIcon icon={Tick02Icon} />}
            Marcar leídas
          </Button>
        </div>

        <div className="flex max-h-96 flex-col overflow-y-auto p-1">
          {loading ? (
            <div
              role="status"
              aria-label="Cargando notificaciones"
              className="flex flex-col gap-1"
            >
              {[...Array(4).keys()].map((key) => (
                <div key={key} className="flex items-start gap-2.5 rounded-md p-2">
                  <Skeleton className="size-8 shrink-0 rounded-lg" />
                  <div className="flex min-w-0 flex-1 flex-col gap-1.5">
                    <Skeleton className="h-3.5 w-3/5" />
                    <Skeleton className="h-3 w-full" />
                    <Skeleton className="h-2.5 w-16" />
                  </div>
                </div>
              ))}
            </div>
          ) : error ? (
            <p role="alert" className="p-3 text-sm text-destructive">
              {error}
            </p>
          ) : items && items.length > 0 ? (
            items.map((notification) => (
              <Button
                key={notification.id}
                variant="ghost"
                onClick={() => openNotification(notification)}
                className={`h-auto w-full items-start justify-start gap-2.5 rounded-md p-2 text-left font-normal whitespace-normal ${
                  notification.isRead ? "" : "bg-muted/60"
                }`}
              >
                <NotificationIcon type={notification.type} />
                <span className="flex min-w-0 flex-1 flex-col gap-0.5">
                  <span className="flex items-center gap-1.5">
                    {!notification.isRead && (
                      <span
                        className="size-1.5 shrink-0 rounded-full bg-primary"
                        aria-label="Sin leer"
                      />
                    )}
                    <span className="truncate text-sm font-medium">{notification.title}</span>
                  </span>
                  <span className="line-clamp-2 text-xs text-muted-foreground">
                    {notification.message}
                  </span>
                  <span className="text-[11px] text-muted-foreground">
                    <LocalDateTime value={notification.createdAt} dateStyle="short" />
                  </span>
                </span>
              </Button>
            ))
          ) : (
            <div className="flex flex-col items-center gap-1 p-6 text-center">
              <HugeiconsIcon
                icon={NotificationBlock01Icon}
                size={24}
                className="text-muted-foreground"
              />
              <p className="text-sm font-medium">Sin notificaciones</p>
              <p className="text-xs text-muted-foreground">
                Aquí aparecerán las menciones y novedades de tus equipos.
              </p>
            </div>
          )}
        </div>

        <div className="flex items-center justify-between gap-2 border-t p-1">
          <Button
            variant="ghost"
            size="sm"
            render={
              <Link href="/settings/notifications">
                <HugeiconsIcon icon={Settings01Icon} />
                Preferencias
              </Link>
            }
          />
          <Button
            variant="ghost"
            size="sm"
            render={
              <Link href="/notifications">
                Ver todas
                <HugeiconsIcon icon={ArrowRight01Icon} />
              </Link>
            }
          />
        </div>
      </PopoverContent>
    </Popover>
  );
}
