import "server-only";

import { serverApiFetch } from "./server";

export interface UserResponse {
  id: string;
  name: string | null;
  firstSurname: string | null;
  secondSurname: string | null;
  fullName: string | null;
  email: string;
  phoneNumber: string | null;
  profilePhotoUrl: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Campos editables del perfil. En PATCH, los campos ausentes no se modifican. */
export interface UpdateProfileRequest {
  name?: string;
  firstSurname?: string;
  secondSurname?: string | null;
  email?: string;
  phoneNumber?: string | null;
  profilePhotoUrl?: string | null;
  /** Confirmación de la contraseña actual; se verifica cuando se envía. */
  currentPassword?: string;
  /** Cambia la contraseña si se envía (alias backend: password). */
  newPassword?: string;
}

export const serverUsers = {
  /** Perfil del usuario autenticado (GET /api/users/me). */
  me(): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me");
  },
  get(id: string): Promise<UserResponse> {
    return serverApiFetch<UserResponse>(`/users/${encodeURIComponent(id)}`);
  },
};
