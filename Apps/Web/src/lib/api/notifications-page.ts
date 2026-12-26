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

const PAGE_SIZE = 20;

export const getUnreadCount = cache(() =>
  toResult(async () => (await serverNotifications.unreadCount()).count),
);

/** Si la página pedida ya no existe, por ejemplo al eliminar, devuelve la última. */
export async function getNotificationsPage(
  query: GetNotificationsQuery,
): Promise<PagedResponse<NotificationItem>> {
  const request = { ...query, PageSize: PAGE_SIZE };
  let result = await serverNotifications.list(request);
  if (result.totalPages > 0 && result.page > result.totalPages) {
    result = await serverNotifications.list({ ...request, Page: result.totalPages });
  }
  return { ...result, items: await addLinks(result.items) };
}

/** Las menciones solo traen la tarea, así que su proyecto se consulta aparte. */
async function addLinks(notifications: NotificationResponse[]): Promise<NotificationItem[]> {
  const taskIds = new Set(
    notifications.flatMap(({ projectId, taskId }) => (!projectId && taskId ? [taskId] : [])),
  );
  const taskProjects = new Map(
    await Promise.all(
      [...taskIds].map(async (id) => {
        // Sin acceso a la tarea no hay enlace, pero la notificación se muestra igual.
        const task = await serverTasks.get(id).catch(() => null);
        return [id, task?.projectId ?? null] as const;
      }),
    ),
  );

  return notifications.map((notification) => {
    const { type, projectId, taskId } = notification;
    const targetProject = projectId ?? (taskId && taskProjects.get(taskId));
    if (type === NotificationType.TeamInvitation) return { ...notification, href: "/teams" };
    return { ...notification, href: targetProject ? `/projects/${targetProject}` : null };
  });
}
