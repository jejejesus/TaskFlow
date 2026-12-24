import "server-only";

import { serverApiFetch } from "./server";

// ============================================
// Tipos / DTOs
// ============================================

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

export const getUser = {
  /** Perfil del usuario autenticado (GET /api/users/me). */
  me(): Promise<UserResponse> {
    return serverApiFetch<UserResponse>("/users/me");
  },
  get(id: string): Promise<UserResponse> {
    return serverApiFetch<UserResponse>(`/users/${encodeURIComponent(id)}`);
  },
};
