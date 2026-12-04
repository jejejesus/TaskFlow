import { apiFetch } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export enum TeamRole {
  Admin = 1,
  Member = 2,
  Viewer = 3,
}

export enum TeamInvitationStatus {
  Pending = 1,
  Accepted = 2,
  Rejected = 3,
  Expired = 4,
}

export const teamRoleLabels: Record<TeamRole, string> = {
  [TeamRole.Admin]: "Administrador",
  [TeamRole.Member]: "Integrante",
  [TeamRole.Viewer]: "Solo lectura",
};

export const teamInvitationStatusLabels: Record<TeamInvitationStatus, string> = {
  [TeamInvitationStatus.Pending]: "Pendiente",
  [TeamInvitationStatus.Accepted]: "Aceptada",
  [TeamInvitationStatus.Rejected]: "Rechazada",
  [TeamInvitationStatus.Expired]: "Expirada",
};

export interface TeamResponse {
  id: string;
  name: string;
  description: string | null;
  ownerId: string;
  currentUserRole: TeamRole;
  memberCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface TeamMemberResponse {
  userId: string;
  fullName: string | null;
  email: string;
  profilePhotoUrl: string | null;
  role: TeamRole;
  joinedAt: string;
}

export interface TeamInvitationResponse {
  id: string;
  teamId: string;
  teamName: string;
  email: string;
  role: TeamRole;
  status: TeamInvitationStatus;
  invitedByName: string | null;
  createdAt: string;
  expiresAt: string;
}

export interface CreateTeamRequest {
  name: string;
  description?: string | null;
}

export interface UpdateTeamRequest {
  name: string;
  description?: string | null;
}

export interface CreateTeamInvitationRequest {
  email: string;
  role?: TeamRole;
}

export interface UpdateTeamMemberRoleRequest {
  role: TeamRole;
}

// ============================================
// Servicio de Teams
// ============================================

export const teamsApi = {
  /** POST /api/teams */
  create(body: CreateTeamRequest): Promise<TeamResponse> {
    return apiFetch<TeamResponse>("/teams", { method: "POST", body: JSON.stringify(body) });
  },

  /** GET /api/teams */
  list(): Promise<TeamResponse[]> {
    return apiFetch<TeamResponse[]>("/teams", { method: "GET" });
  },

  /** GET /api/teams/{id} */
  getById(id: string): Promise<TeamResponse> {
    return apiFetch<TeamResponse>(`/teams/${id}`, { method: "GET" });
  },

  /** PUT /api/teams/{id} */
  update(id: string, body: UpdateTeamRequest): Promise<TeamResponse> {
    return apiFetch<TeamResponse>(`/teams/${id}`, { method: "PUT", body: JSON.stringify(body) });
  },

  /** DELETE /api/teams/{id} */
  remove(id: string): Promise<void> {
    return apiFetch<void>(`/teams/${id}`, { method: "DELETE" });
  },

  /** GET /api/teams/{id}/members */
  getMembers(id: string): Promise<TeamMemberResponse[]> {
    return apiFetch<TeamMemberResponse[]>(`/teams/${id}/members`, { method: "GET" });
  },

  /** PUT /api/teams/{id}/members/{userId}/role */
  updateMemberRole(teamId: string, userId: string, role: TeamRole): Promise<TeamMemberResponse> {
    return apiFetch<TeamMemberResponse>(`/teams/${teamId}/members/${userId}/role`, {
      method: "PUT",
      body: JSON.stringify({ role }),
    });
  },

  /** DELETE /api/teams/{id}/members/{userId} */
  removeMember(teamId: string, userId: string): Promise<void> {
    return apiFetch<void>(`/teams/${teamId}/members/${userId}`, { method: "DELETE" });
  },

  /** GET /api/teams/{id}/invitations */
  getInvitations(id: string): Promise<TeamInvitationResponse[]> {
    return apiFetch<TeamInvitationResponse[]>(`/teams/${id}/invitations`, { method: "GET" });
  },

  /** POST /api/teams/{id}/invitations */
  invite(id: string, body: CreateTeamInvitationRequest): Promise<TeamInvitationResponse> {
    return apiFetch<TeamInvitationResponse>(`/teams/${id}/invitations`, {
      method: "POST",
      body: JSON.stringify(body),
    });
  },

  /** DELETE /api/teams/{id}/invitations/{invitationId} */
  revokeInvitation(teamId: string, invitationId: string): Promise<void> {
    return apiFetch<void>(`/teams/${teamId}/invitations/${invitationId}`, { method: "DELETE" });
  },

  /** GET /api/teams/invitations/mine */
  getMyInvitations(): Promise<TeamInvitationResponse[]> {
    return apiFetch<TeamInvitationResponse[]>("/teams/invitations/mine", { method: "GET" });
  },

  /** POST /api/teams/invitations/{id}/accept */
  acceptInvitation(invitationId: string): Promise<TeamResponse> {
    return apiFetch<TeamResponse>(`/teams/invitations/${invitationId}/accept`, {
      method: "POST",
    });
  },

  /** POST /api/teams/invitations/{id}/reject */
  rejectInvitation(invitationId: string): Promise<void> {
    return apiFetch<void>(`/teams/invitations/${invitationId}/reject`, {
      method: "POST",
    });
  },
};
