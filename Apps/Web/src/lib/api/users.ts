import "server-only";

import type { ChangePasswordRequest, UpdateProfileRequest, UserResponse } from "./account";
import { serverApiFetch } from "./server";

export type { UserResponse } from "./account";

export const getUser = {
  /** Perfil del usuario autenticado (GET /api/users/me). */
  me(): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me");
  },
  get(id: string): Promise<UserResponse> {
    return serverApiFetch<UserResponse>(`/users/${encodeURIComponent(id)}`);
  },
  /** Cambia solo los campos enviados (PATCH /api/users/me). */
  update(request: UpdateProfileRequest | ChangePasswordRequest): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me", {
      method: "PATCH",
      body: JSON.stringify(request),
    });
  },
  saveTimeZone(timeZone: string): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me", {
      method: "PATCH",
      body: JSON.stringify({ timeZone }),
    });
  },
  /** Sube la foto de perfil o reemplaza la actual (PUT /api/users/me/photo). */
  async uploadPhoto(file: File): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me/photo", {
      method: "PUT",
      headers: { "Content-Type": file.type },
      body: await file.arrayBuffer(),
    });
  },
  removePhoto(): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me/photo", { method: "DELETE" });
  },
};
