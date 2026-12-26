export enum NotificationType {
  Mention = 1,
  TeamInvitation = 2,
  TeamActivity = 3,
  System = 4,
}

export interface NotificationResponse {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  actorUserId: string | null;
  actorName: string | null;
  teamId: string | null;
  projectId: string | null;
  taskId: string | null;
  isRead: boolean;
  createdAt: string;
  readAt: string | null;
}

/** Notificación con la página a la que lleva; `href` es null si ya no hay a dónde ir. */
export interface NotificationItem extends NotificationResponse {
  href: string | null;
}

export interface GetNotificationsQuery {
  Page?: number;
  PageSize?: number;
  IsRead?: boolean;
  Type?: NotificationType;
}

export function buildNotificationsQuery(query: GetNotificationsQuery): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined) params.set(key, String(value));
  }
  const value = params.toString();
  return value ? `?${value}` : "";
}
