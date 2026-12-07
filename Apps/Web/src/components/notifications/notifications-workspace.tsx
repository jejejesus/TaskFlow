"use client";

import { useState } from "react";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import {
  ArrowRight01Icon,
  Delete02Icon,
  NotificationBlock01Icon,
  Tick02Icon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { toast } from "@/components/ui/toast";
import { LocalDateTime } from "@/components/local-date-time";
import { PaginationControls } from "@/components/pagination-controls";
import { SessionExpired } from "@/components/session-expired";
import { NotificationIcon } from "@/components/notifications/notification-icon";
import {
  deleteNotificationAction,
  markAllNotificationsReadAction,
  markNotificationReadAction,
} from "@/actions/notification-actions";
import {
  notificationTypeLabels,
  type GetNotificationsQuery,
  type NotificationResponse,
} from "@/lib/api/notifications";
import type { PagedResponse } from "@/lib/api/helper";

const typeOptions = Object.entries(notificationTypeLabels).map(([value, label]) => ({
  value,
  label,
}));
const ALL = "all";
const typeFilterOptions = [{ value: ALL, label: "Todos" }, ...typeOptions];

function notifyNotificationsChanged() {
  window.dispatchEvent(new Event("notifications:changed"));
}

function notificationHref(notification: NotificationResponse): string | null {
  if (notification.projectId) return `/projects/${notification.projectId}?view=list`;
  if (notification.teamId) return `/teams/${notification.teamId}`;
  return null;
}

export function NotificationsWorkspace({
  notifications,
  query,
  filter,
  unreadCount,
}: {
  notifications: PagedResponse<NotificationResponse>;
  query: GetNotificationsQuery;
  filter: "all" | "unread" | "read";
  unreadCount: number;
}) {
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const [busyId, setBusyId] = useState<string | null>(null);
  const [markingAll, setMarkingAll] = useState(false);
  const [expired, setExpired] = useState(false);

  function updateParams(updates: Record<string, string | null>) {
    const params = new URLSearchParams(searchParams.toString());
    for (const [key, value] of Object.entries(updates)) {
      if (value === null || value === "") params.delete(key);
      else params.set(key, value);
    }
    const value = params.toString();
    router.replace(`${pathname}${value ? `?${value}` : ""}`, { scroll: false });
  }

  async function markAsRead(notification: NotificationResponse) {
    if (notification.isRead || busyId) return;
    setBusyId(notification.id);
    try {
      const result = await markNotificationReadAction(notification.id);
      if (!result.success) {
        setExpired(result.status === 401);
        toast.add({
          title: "No se pudo marcar como leída",
          description: result.error,
          type: "error",
        });
        return;
      }
      router.refresh();
      notifyNotificationsChanged();
    } catch {
      toast.add({ title: "No se pudo marcar como leída", type: "error" });
    } finally {
      setBusyId(null);
    }
  }

  async function markAllAsRead() {
    if (markingAll) return;
    setMarkingAll(true);
    try {
      const result = await markAllNotificationsReadAction();
      if (!result.success) {
        setExpired(result.status === 401);
        toast.add({
          title: "No se pudieron marcar como leídas",
          description: result.error,
          type: "error",
        });
        return;
      }
      toast.add({ title: "Todas las notificaciones están leídas", type: "success" });
      router.refresh();
      notifyNotificationsChanged();
    } catch {
      toast.add({ title: "No se pudieron marcar como leídas", type: "error" });
    } finally {
      setMarkingAll(false);
    }
  }

  async function remove(notification: NotificationResponse) {
    if (busyId) return;
    setBusyId(notification.id);
    try {
      const result = await deleteNotificationAction(notification.id);
      if (!result.success) {
        setExpired(result.status === 401);
        toast.add({
          title: "No se pudo eliminar la notificación",
          description: result.error,
          type: "error",
        });
        return;
      }
      toast.add({ title: "Notificación eliminada", type: "success" });
      router.refresh();
      notifyNotificationsChanged();
    } catch {
      toast.add({ title: "No se pudo eliminar la notificación", type: "error" });
    } finally {
      setBusyId(null);
    }
  }

  const hasFilters = filter !== "all" || query.Type !== undefined;

  return (
    <div className="flex flex-col gap-6">
      {expired && <SessionExpired />}

      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="flex flex-wrap items-end gap-2">
          <Tabs
            value={filter}
            onValueChange={(value) => {
              if (value === "all" || value === "unread" || value === "read") {
                updateParams({ filter: value, page: null });
              }
            }}
          >
            <TabsList>
              <TabsTrigger value="all">Todas</TabsTrigger>
              <TabsTrigger value="unread">
                Sin leer{unreadCount > 0 ? ` (${unreadCount})` : ""}
              </TabsTrigger>
              <TabsTrigger value="read">Leídas</TabsTrigger>
            </TabsList>
          </Tabs>

          <Field className="w-44">
            <FieldLabel htmlFor="notification-type">Tipo</FieldLabel>
            <Select
              items={typeFilterOptions}
              value={query.Type ? String(query.Type) : ALL}
              onValueChange={(value) =>
                updateParams({ type: value === ALL ? null : (value ?? null), page: null })
              }
            >
              <SelectTrigger id="notification-type" className="w-full">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent alignItemWithTrigger>
                <SelectGroup>
                  {typeFilterOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>
        </div>

        <div className="flex items-center gap-2">
          <span className="text-sm text-muted-foreground">
            {notifications.totalCount}{" "}
            {notifications.totalCount === 1 ? "notificación" : "notificaciones"}
          </span>
          <Button
            variant="outline"
            onClick={markAllAsRead}
            disabled={markingAll || unreadCount === 0}
          >
            {markingAll ? <Spinner /> : <HugeiconsIcon icon={Tick02Icon} />}
            Marcar todas como leídas
          </Button>
        </div>
      </div>

      {notifications.items.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={NotificationBlock01Icon} strokeWidth={2} />
            </EmptyMedia>
            <EmptyTitle>{hasFilters ? "Sin resultados" : "Sin notificaciones"}</EmptyTitle>
            <EmptyDescription>
              {hasFilters
                ? "No hay notificaciones que coincidan con el filtro seleccionado."
                : "Cuando te mencionen o haya novedades en tus equipos, aparecerán aquí."}
            </EmptyDescription>
          </EmptyHeader>
          {hasFilters && (
            <Button
              variant="outline"
              onClick={() => updateParams({ filter: null, type: null, page: null })}
            >
              Limpiar filtros
            </Button>
          )}
        </Empty>
      ) : (
        <>
          <ul className="flex flex-col gap-2" aria-label="Lista de notificaciones">
            {notifications.items.map((notification) => {
              const href = notificationHref(notification);
              const busy = busyId === notification.id;
              return (
                <li
                  key={notification.id}
                  className={`flex flex-wrap items-start gap-3 rounded-xl border p-3 ${
                    notification.isRead ? "bg-card" : "bg-muted/30"
                  }`}
                >
                  <NotificationIcon type={notification.type} />

                  <div className="flex min-w-0 flex-1 flex-col gap-1">
                    <div className="flex flex-wrap items-center gap-2">
                      {!notification.isRead && (
                        <span className="size-2 rounded-full bg-primary" aria-label="Sin leer" />
                      )}
                      <span className="font-medium">{notification.title}</span>
                      <Badge variant="outline">{notificationTypeLabels[notification.type]}</Badge>
                    </div>
                    <p className="text-sm text-muted-foreground">{notification.message}</p>
                    <p className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                      {notification.actorName && <span>{notification.actorName}</span>}
                      <LocalDateTime value={notification.createdAt} />
                    </p>
                  </div>

                  <div className="flex items-center gap-1">
                    {href && (
                      <Button
                        variant="ghost"
                        size="sm"
                        onClick={() => {
                          if (!notification.isRead) void markAsRead(notification);
                        }}
                        render={
                          <Link href={href}>
                            Abrir
                            <HugeiconsIcon icon={ArrowRight01Icon} />
                          </Link>
                        }
                      />
                    )}
                    {!notification.isRead && (
                      <Button
                        variant="ghost"
                        size="icon-sm"
                        aria-label={`Marcar como leída: ${notification.title}`}
                        disabled={busy}
                        onClick={() => markAsRead(notification)}
                      >
                        {busy ? <Spinner /> : <HugeiconsIcon icon={Tick02Icon} />}
                      </Button>
                    )}
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Eliminar notificación: ${notification.title}`}
                      disabled={busy}
                      onClick={() => remove(notification)}
                    >
                      {busy ? <Spinner /> : <HugeiconsIcon icon={Delete02Icon} />}
                    </Button>
                  </div>
                </li>
              );
            })}
          </ul>

          <PaginationControls
            page={notifications.page}
            totalPages={notifications.totalPages}
            onPageChange={(page) => updateParams({ page: String(page) })}
            label="Paginación de notificaciones"
          />
        </>
      )}
    </div>
  );
}
