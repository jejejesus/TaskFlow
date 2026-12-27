"use server";

import {
  getPhotoError,
  PASSWORD_MAX_LENGTH,
  passwordRules,
  PROFILE_MAX_LENGTHS,
  type ChangePasswordRequest,
  type ProfileValues,
  type UpdateProfileRequest,
  type UserResponse,
} from "@/lib/api/account";
import { toResult, type ActionResult } from "@/lib/api/action-result";
import type { NotificationPreferences } from "@/lib/api/notifications";
import { serverNotifications } from "@/lib/api/server";
import { getUser } from "@/lib/api/users";

const REQUIRED_FIELDS = ["name", "firstSurname", "email"] as const;
const OPTIONAL_FIELDS = ["secondSurname", "phoneNumber"] as const;

/** Actualiza solo los campos recibidos; un campo opcional vacío se borra. */
export async function updateProfile(
  changes: Partial<ProfileValues>,
): Promise<ActionResult<UserResponse>> {
  const request: UpdateProfileRequest = {};

  for (const field of [...REQUIRED_FIELDS, ...OPTIONAL_FIELDS]) {
    const value: unknown = changes?.[field];
    if (value === undefined) continue;
    if (typeof value !== "string" || value.trim().length > PROFILE_MAX_LENGTHS[field]) {
      return { ok: false, error: "Los datos del perfil no son válidos." };
    }
  }
  for (const field of REQUIRED_FIELDS) {
    const value = changes?.[field]?.trim();
    if (value === "") {
      return { ok: false, error: "El nombre, el primer apellido y el correo son obligatorios." };
    }
    if (value !== undefined) request[field] = value;
  }
  for (const field of OPTIONAL_FIELDS) {
    const value = changes?.[field]?.trim();
    if (value !== undefined) request[field] = value || null;
  }

  return toResult(() => getUser.update(request));
}

export async function uploadProfilePhoto(formData: FormData): Promise<ActionResult<UserResponse>> {
  const file = formData.get("photo");
  if (!(file instanceof File)) return { ok: false, error: "Elige una imagen." };

  const error = getPhotoError(file);
  if (error) return { ok: false, error };

  return toResult(() => getUser.uploadPhoto(file));
}

export async function removeProfilePhoto(): Promise<ActionResult<UserResponse>> {
  return toResult(() => getUser.removePhoto());
}

export async function changePassword(input: ChangePasswordRequest): Promise<ActionResult<void>> {
  const { currentPassword, newPassword } = input ?? {};

  if (typeof currentPassword !== "string" || !currentPassword.trim()) {
    return { ok: false, error: "Escribe tu contraseña actual." };
  }
  if (
    typeof newPassword !== "string" ||
    newPassword.length > PASSWORD_MAX_LENGTH ||
    !passwordRules.every((rule) => rule.test(newPassword))
  ) {
    return { ok: false, error: "La nueva contraseña no cumple los requisitos." };
  }

  return toResult(async () => {
    await getUser.update({ currentPassword, newPassword });
  });
}

/** La API valida que la zona exista. */
export async function saveTimeZone(timeZone: string): Promise<ActionResult<void>> {
  if (typeof timeZone !== "string" || !timeZone) {
    return { ok: false, error: "La zona horaria no es válida." };
  }

  return toResult(async () => {
    await getUser.saveTimeZone(timeZone);
  });
}

export async function updateNotificationPreferences(
  input: NotificationPreferences,
): Promise<ActionResult<NotificationPreferences>> {
  const {
    emailEnabled,
    emailForMentions,
    emailForInvitations,
    emailForTeamActivity,
    emailForAssignments,
    emailForComments,
    emailForDueDates,
  } = input ?? {};
  const request = {
    emailEnabled,
    emailForMentions,
    emailForInvitations,
    emailForTeamActivity,
    emailForAssignments,
    emailForComments,
    emailForDueDates,
  };

  if (Object.values(request).some((value) => typeof value !== "boolean")) {
    return { ok: false, error: "Las preferencias no son válidas." };
  }
  return toResult(() => serverNotifications.updatePreferences(request));
}
