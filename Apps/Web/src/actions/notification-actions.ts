"use server";

import { revalidatePath } from "next/cache";
import { ApiError } from "@/lib/api/helper";
import { serverApiFetch } from "@/lib/api/server";
import type {
  NotificationPreferenceResponse,
  UpdateNotificationPreferencesRequest,
} from "@/lib/api/notifications";

export type NotificationActionResult<T> =
  | { success: true; data: T }
  | { success: false; error: string; status?: number };

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function errorResult(cause: unknown): NotificationActionResult<never> {
  if (cause instanceof ApiError)
    return { success: false, error: cause.message, status: cause.status };
  return { success: false, error: "No se pudo completar la operación." };
}

function revalidateNotifications() {
  try {
    revalidatePath("/notifications", "page");
    revalidatePath("/settings/notifications", "page");
  } catch (error) {
    console.error("Unable to revalidate notification data", error);
  }
}

export async function markNotificationReadAction(
  id: string,
): Promise<NotificationActionResult<null>> {
  if (typeof id !== "string" || !guidPattern.test(id)) {
    return { success: false, error: "El identificador de la notificación no es válido." };
  }

  try {
    await serverApiFetch<void>(`/notifications/${id}/read`, { method: "POST" });
    revalidateNotifications();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function markAllNotificationsReadAction(): Promise<NotificationActionResult<null>> {
  try {
    await serverApiFetch<void>("/notifications/read-all", { method: "POST" });
    revalidateNotifications();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function deleteNotificationAction(
  id: string,
): Promise<NotificationActionResult<null>> {
  if (typeof id !== "string" || !guidPattern.test(id)) {
    return { success: false, error: "El identificador de la notificación no es válido." };
  }

  try {
    await serverApiFetch<void>(`/notifications/${id}`, { method: "DELETE" });
    revalidateNotifications();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function updateNotificationPreferencesAction(
  input: UpdateNotificationPreferencesRequest,
): Promise<NotificationActionResult<NotificationPreferenceResponse>> {
  if (
    !input ||
    typeof input.emailEnabled !== "boolean" ||
    typeof input.emailForMentions !== "boolean" ||
    typeof input.emailForInvitations !== "boolean" ||
    typeof input.emailForTeamActivity !== "boolean"
  ) {
    return { success: false, error: "Las preferencias de notificación no son válidas." };
  }

  try {
    const data = await serverApiFetch<NotificationPreferenceResponse>(
      "/notifications/preferences",
      {
        method: "PUT",
        body: JSON.stringify({
          emailEnabled: input.emailEnabled,
          emailForMentions: input.emailForMentions,
          emailForInvitations: input.emailForInvitations,
          emailForTeamActivity: input.emailForTeamActivity,
        }),
      },
    );
    revalidateNotifications();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}
