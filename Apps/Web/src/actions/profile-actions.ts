"use server";

import { revalidatePath } from "next/cache";
import { ApiError } from "@/lib/api/helper";
import { serverApiFetch } from "@/lib/api/server";
import type { UpdateProfileRequest, UserResponse } from "@/lib/api/users";

export type ProfileActionState =
  | { success?: boolean; error?: string | null; fieldErrors?: Record<string, string> }
  | null;

export type ActionResult<T> =
  | { success: true; data: T }
  | { success: false; error: string; status?: number };

function errorResult(cause: unknown): { success: false; error: string; status?: number } {
  if (cause instanceof ApiError) {
    return { success: false, error: cause.message, status: cause.status };
  }
  return { success: false, error: "No se pudo completar la operación." };
}

function refreshProfile() {
  try {
    revalidatePath("/profile");
    revalidatePath("/", "layout");
  } catch (error) {
    console.error("No se pudo revalidar el perfil", error);
  }
}

/** Perfil actual del usuario autenticado. */
export async function getProfileAction(): Promise<ActionResult<UserResponse>> {
  try {
    const data = await serverApiFetch<UserResponse>("/users/me");
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

/**
 * PATCH /api/users/me — actualización parcial. Solo los campos enviados cambian;
 * phoneNumber / profilePhotoUrl / secondSurname se borran enviándolos como null.
 */
export async function updateProfileAction(
  input: UpdateProfileRequest,
): Promise<ActionResult<UserResponse>> {
  if (!input || typeof input !== "object") {
    return { success: false, error: "Los datos del perfil no son válidos." };
  }

  // Confirmación de contraseña puramente cliente; no se envía al backend.
  const body: Record<string, unknown> = {};

  if (input.name !== undefined) body.name = input.name?.trim();
  if (input.firstSurname !== undefined) body.firstSurname = input.firstSurname?.trim();
  if (input.secondSurname !== undefined)
    body.secondSurname = input.secondSurname === null ? null : input.secondSurname?.trim() || null;
  if (input.email !== undefined) body.email = input.email?.trim();
  if (input.phoneNumber !== undefined)
    body.phoneNumber = input.phoneNumber === null ? null : input.phoneNumber?.trim() || null;
  if (input.profilePhotoUrl !== undefined)
    body.profilePhotoUrl =
      input.profilePhotoUrl === null ? null : input.profilePhotoUrl?.trim() || null;
  if (input.currentPassword !== undefined && input.currentPassword !== "")
    body.currentPassword = input.currentPassword;
  if (input.newPassword !== undefined && input.newPassword !== "")
    body.newPassword = input.newPassword;

  try {
    const data = await serverApiFetch<UserResponse>("/users/me", {
      method: "PATCH",
      body: JSON.stringify(body),
    });
    refreshProfile();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

/**
 * PUT /api/users/me — actualización con reemplazo de los campos enviados.
 */
export async function replaceProfileAction(
  input: UpdateProfileRequest,
): Promise<ActionResult<UserResponse>> {
  if (!input || typeof input !== "object") {
    return { success: false, error: "Los datos del perfil no son válidos." };
  }

  const body: Record<string, unknown> = {};

  if (input.name !== undefined) body.name = input.name?.trim();
  if (input.firstSurname !== undefined) body.firstSurname = input.firstSurname?.trim();
  if (input.secondSurname !== undefined)
    body.secondSurname = input.secondSurname === null ? null : input.secondSurname?.trim() || null;
  if (input.email !== undefined) body.email = input.email?.trim();
  // PUT: null borra; omitido conserva.
  if (input.phoneNumber !== undefined)
    body.phoneNumber = input.phoneNumber === null ? null : input.phoneNumber?.trim() || null;
  if (input.profilePhotoUrl !== undefined)
    body.profilePhotoUrl =
      input.profilePhotoUrl === null ? null : input.profilePhotoUrl?.trim() || null;
  if (input.currentPassword !== undefined && input.currentPassword !== "")
    body.currentPassword = input.currentPassword;
  if (input.newPassword !== undefined && input.newPassword !== "")
    body.newPassword = input.newPassword;

  try {
    const data = await serverApiFetch<UserResponse>("/users/me", {
      method: "PUT",
      body: JSON.stringify(body),
    });
    refreshProfile();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}
