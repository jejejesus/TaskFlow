import { apiFetch, type PagedResponse } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export enum NotificationType {
  Mention = 1,
  TeamInvitation = 2,
  TeamActivity = 3,
  System = 4,
}

export const notificationTypeLabels: Record<NotificationType, string> = {
  [NotificationType.Mention]: "Mención",
  [NotificationType.TeamInvitation]: "Invitación",
  [NotificationType.TeamActivity]: "Actividad del equipo",
  [NotificationType.System]: "Sistema",
};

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

export interface GetNotificationsQuery {
  Page?: number;
  PageSize?: number;
  IsRead?: boolean;
  Type?: NotificationType;
}

export interface NotificationUnreadCountResponse {
  count: number;
}

export interface NotificationPreferenceResponse {
  userId: string;
  emailEnabled: boolean;
  emailForMentions: boolean;
  emailForInvitations: boolean;
  emailForTeamActivity: boolean;
  updatedAt: string;
}

export interface UpdateNotificationPreferencesRequest {
  emailEnabled: boolean;
  emailForMentions: boolean;
  emailForInvitations: boolean;
  emailForTeamActivity: boolean;
}

export function buildNotificationQuery(query: GetNotificationsQuery = {}): string {
  const params = new URLSearchParams();
  if (query.Page !== undefined) params.set("Page", String(query.Page));
  if (query.PageSize !== undefined) params.set("PageSize", String(query.PageSize));
  if (query.IsRead !== undefined) params.set("IsRead", String(query.IsRead));
  if (query.Type !== undefined) params.set("Type", String(query.Type));
  const value = params.toString();
  return value ? `?${value}` : "";
}

// ============================================
// Servicio de Notifications
// ============================================

export const notificationsApi = {
  /** GET /api/notifications */
  list(query: GetNotificationsQuery = {}): Promise<PagedResponse<NotificationResponse>> {
    return apiFetch<PagedResponse<NotificationResponse>>(
      `/notifications${buildNotificationQuery(query)}`,
      { method: "GET" },
    );
  },

  /** GET /api/notifications/unread-count */
  unreadCount(): Promise<NotificationUnreadCountResponse> {
    return apiFetch<NotificationUnreadCountResponse>("/notifications/unread-count", {
      method: "GET",
    });
  },

  /** POST /api/notifications/{id}/read */
  markAsRead(id: string): Promise<NotificationResponse> {
    return apiFetch<NotificationResponse>(`/notifications/${id}/read`, { method: "POST" });
  },

  /** POST /api/notifications/read-all */
  markAllAsRead(): Promise<void> {
    return apiFetch<void>("/notifications/read-all", { method: "POST" });
  },

  /** DELETE /api/notifications/{id} */
  remove(id: string): Promise<void> {
    return apiFetch<void>(`/notifications/${id}`, { method: "DELETE" });
  },

  /** GET /api/notifications/preferences */
  getPreferences(): Promise<NotificationPreferenceResponse> {
    return apiFetch<NotificationPreferenceResponse>("/notifications/preferences", {
      method: "GET",
    });
  },

  /** PUT /api/notifications/preferences */
  updatePreferences(
    body: UpdateNotificationPreferencesRequest,
  ): Promise<NotificationPreferenceResponse> {
    return apiFetch<NotificationPreferenceResponse>("/notifications/preferences", {
      method: "PUT",
      body: JSON.stringify(body),
    });
  },
};
