"use client";

import { useTransition } from "react";
import { usePathname, useRouter } from "next/navigation";
import PageNavigation from "@/components/page-navigation";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import type { PagedResponse } from "@/lib/api/helper";
import type { GetNotificationsQuery, NotificationItem } from "@/lib/api/notifications";
import MarkAllReadButton from "./mark-all-read-button";
import NotificationCard from "./notification-card";
import NotificationsEmpty from "./notifications-empty";
import NotificationsFilters from "./notifications-filters";

/** Los filtros y la página viven en la URL; el servidor vuelve a pedir la lista al cambiarlos. */
export default function NotificationsView({
  query,
  result,
  hasUnread,
}: {
  query: GetNotificationsQuery;
  result: PagedResponse<NotificationItem>;
  hasUnread: boolean;
}) {
  const router = useRouter();
  const pathname = usePathname();
  const [isPending, startTransition] = useTransition();
  useRealtimeRefresh(({ type }) => type === "notifications");
  const hasFilters = query.Type !== undefined || query.IsRead !== undefined;

  function navigate({ Type, IsRead, Page = 1 }: GetNotificationsQuery) {
    const params = new URLSearchParams();
    if (Type !== undefined) params.set("type", String(Type));
    if (IsRead !== undefined) params.set("read", String(IsRead));
    if (Page > 1) params.set("page", String(Page));
    const search = params.toString();
    startTransition(() => router.replace(search ? `${pathname}?${search}` : pathname));
  }

  // También actualiza el contador de la campana, que está en el layout.
  function refresh() {
    startTransition(() => router.refresh());
  }

  return (
    <div aria-busy={isPending} className="flex flex-1 flex-col gap-4 pt-3">
      <div className="flex flex-wrap items-end justify-between gap-2">
        <NotificationsFilters
          query={query}
          onChange={(filters) => navigate({ ...query, ...filters, Page: 1 })}
        />
        <MarkAllReadButton disabled={!hasUnread || isPending} onMarked={refresh} />
      </div>

      {result.items.length === 0 ? (
        <NotificationsEmpty onClear={hasFilters ? () => navigate({}) : undefined} />
      ) : (
        <>
          <ul className="flex flex-col gap-2">
            {result.items.map((notification) => (
              <li key={notification.id}>
                <NotificationCard notification={notification} onChanged={refresh} />
              </li>
            ))}
          </ul>
          <PageNavigation
            result={result}
            singular="notificación"
            plural="notificaciones"
            disabled={isPending}
            onPageChange={(Page) => navigate({ ...query, Page })}
          />
        </>
      )}
    </div>
  );
}
