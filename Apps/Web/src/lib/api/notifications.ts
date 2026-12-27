export enum NotificationType {
  Mention = 1,
  TeamInvitation = 2,
  TeamActivity = 3,
  System = 4,
  TaskAssigned = 5,
  TaskComment = 6,
  TaskDue = 7,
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

/** Notificación con la página a la que lleva; `link` es null si ya no hay a dónde ir. */
export interface NotificationItem extends NotificationResponse {
  link: { href: string; label: string } | null;
}

/** Lo que muestra la campana: las más recientes y el total sin leer. */
export interface LatestNotifications {
  items: NotificationItem[];
  unread: number;
}

/** Qué notificaciones llegan también por correo. `emailEnabled` apaga todas. */
export interface NotificationPreferences {
  emailEnabled: boolean;
  emailForMentions: boolean;
  emailForInvitations: boolean;
  emailForTeamActivity: boolean;
  emailForAssignments: boolean;
  emailForComments: boolean;
  emailForDueDates: boolean;
}

export interface NotificationPreferencesResponse extends NotificationPreferences {
  userId: string;
  updatedAt: string;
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
