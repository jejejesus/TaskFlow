import "server-only";

import { cache } from "react";
import { toResult } from "./action-result";
import type { PagedResponse } from "./helper";
import {
  NotificationType,
  type GetNotificationsQuery,
  type NotificationItem,
  type NotificationResponse,
} from "./notifications";
import { serverNotifications, serverTasks } from "./server";

export const getUnreadCount = cache(() =>
  toResult(async () => (await serverNotifications.unreadCount()).count),
);

/** Si la página pedida ya no existe, por ejemplo al eliminar, devuelve la última. */
export async function getNotificationsPage(
  query: GetNotificationsQuery,
): Promise<PagedResponse<NotificationItem>> {
  let result = await serverNotifications.list(query);
  if (result.totalPages > 0 && result.page > result.totalPages) {
    result = await serverNotifications.list({ ...query, Page: result.totalPages });
  }
  return { ...result, items: await addLinks(result.items) };
}

async function addLinks(notifications: NotificationResponse[]): Promise<NotificationItem[]> {
  const taskIds = new Set(notifications.flatMap(({ taskId }) => (taskId ? [taskId] : [])));
  // Sin acceso a la tarea no hay enlace a ella, pero la notificación se muestra igual.
  const availableTasks = new Set(
    (
      await Promise.all(
        [...taskIds].map((id) =>
          serverTasks.get(id).then(
            () => [id],
            () => [],
          ),
        ),
      )
    ).flat(),
  );

  return notifications.map((notification) => ({
    ...notification,
    link: getLink(notification, availableTasks),
  }));
}

function getLink(
  { type, projectId, taskId }: NotificationResponse,
  availableTasks: Set<string>,
): NotificationItem["link"] {
  if (type === NotificationType.TeamInvitation) return { href: "/teams", label: "Ver equipos" };
  if (taskId && availableTasks.has(taskId)) return { href: `/tasks/${taskId}`, label: "Ver tarea" };
  if (projectId) return { href: `/projects/${projectId}`, label: "Ver proyecto" };
  return null;
}
