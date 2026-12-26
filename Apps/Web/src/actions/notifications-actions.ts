"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { NotificationResponse } from "@/lib/api/notifications";
import { serverNotifications } from "@/lib/api/server";

const INVALID_NOTIFICATION = { ok: false as const, error: "La notificación no es válida." };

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
