"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { LatestNotifications, NotificationResponse } from "@/lib/api/notifications";
import { getNotificationsPage } from "@/lib/api/notifications-page";
import { serverNotifications } from "@/lib/api/server";

const INVALID_NOTIFICATION = { ok: false as const, error: "La notificación no es válida." };

export async function listLatestNotifications(): Promise<ActionResult<LatestNotifications>> {
  return toResult(async () => {
    const [page, { count }] = await Promise.all([
      getNotificationsPage({ PageSize: 5 }),
      serverNotifications.unreadCount(),
    ]);
    return { items: page.items, unread: count };
  });
}

export async function markNotificationAsRead(
  id: string,
): Promise<ActionResult<NotificationResponse>> {
  if (!isGuid(id)) return INVALID_NOTIFICATION;
  return toResult(() => serverNotifications.markAsRead(id));
}

export async function markAllNotificationsAsRead(): Promise<ActionResult<void>> {
  return toResult(() => serverNotifications.markAllAsRead());
}

export async function deleteNotification(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return INVALID_NOTIFICATION;
  return toResult(() => serverNotifications.remove(id));
}
