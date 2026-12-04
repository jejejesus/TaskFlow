"use server";

import { revalidatePath } from "next/cache";
import { ApiError } from "@/lib/api/helper";
import { serverApiFetch } from "@/lib/api/server";
import {
  TeamRole,
  type CreateTeamInvitationRequest,
  type CreateTeamRequest,
  type TeamInvitationResponse,
  type TeamMemberResponse,
  type TeamResponse,
} from "@/lib/api/teams";

export type TeamActionResult<T> =
  | { success: true; data: T }
  | { success: false; error: string; status?: number };

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

function errorResult(cause: unknown): TeamActionResult<never> {
  if (cause instanceof ApiError)
    return { success: false, error: cause.message, status: cause.status };
  return { success: false, error: "No se pudo completar la operación." };
}

function revalidateTeams() {
  try {
    revalidatePath("/", "page");
    revalidatePath("/projects", "page");
    revalidatePath("/teams", "page");
    revalidatePath("/teams/[teamSlug]", "page");
  } catch (error) {
    console.error("Unable to revalidate team data", error);
  }
}

export async function saveTeamAction(
  id: string | null,
  input: CreateTeamRequest,
): Promise<TeamActionResult<TeamResponse>> {
  if (
    (id !== null && (typeof id !== "string" || !guidPattern.test(id))) ||
    !input ||
    typeof input.name !== "string" ||
    !input.name.trim() ||
    input.name.trim().length > 100 ||
    (input.description != null &&
      (typeof input.description !== "string" || input.description.length > 500))
  ) {
    return { success: false, error: "Los datos del equipo no son válidos." };
  }

  try {
    const data = await serverApiFetch<TeamResponse>(id ? `/teams/${id}` : "/teams", {
      method: id ? "PUT" : "POST",
      body: JSON.stringify({
        name: input.name.trim(),
        description: input.description,
      }),
    });
    revalidateTeams();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function deleteTeamAction(id: string): Promise<TeamActionResult<null>> {
  if (typeof id !== "string" || !guidPattern.test(id)) {
    return { success: false, error: "El identificador del equipo no es válido." };
  }

  try {
    await serverApiFetch<void>(`/teams/${id}`, { method: "DELETE" });
    revalidateTeams();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function updateMemberRoleAction(
  teamId: string,
  userId: string,
  role: TeamRole,
): Promise<TeamActionResult<TeamMemberResponse>> {
  if (
    typeof teamId !== "string" ||
    !guidPattern.test(teamId) ||
    typeof userId !== "string" ||
    !guidPattern.test(userId) ||
    ![TeamRole.Admin, TeamRole.Member, TeamRole.Viewer].includes(role)
  ) {
    return { success: false, error: "Los datos del integrante no son válidos." };
  }

  try {
    const data = await serverApiFetch<TeamMemberResponse>(
      `/teams/${teamId}/members/${userId}/role`,
      { method: "PUT", body: JSON.stringify({ role }) },
    );
    revalidateTeams();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function removeMemberAction(
  teamId: string,
  userId: string,
): Promise<TeamActionResult<null>> {
  if (
    typeof teamId !== "string" ||
    !guidPattern.test(teamId) ||
    typeof userId !== "string" ||
    !guidPattern.test(userId)
  ) {
    return { success: false, error: "Los datos del integrante no son válidos." };
  }

  try {
    await serverApiFetch<void>(`/teams/${teamId}/members/${userId}`, { method: "DELETE" });
    revalidateTeams();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function inviteMemberAction(
  teamId: string,
  input: CreateTeamInvitationRequest,
): Promise<TeamActionResult<TeamInvitationResponse>> {
  if (
    typeof teamId !== "string" ||
    !guidPattern.test(teamId) ||
    !input ||
    typeof input.email !== "string" ||
    !emailPattern.test(input.email.trim()) ||
    input.email.trim().length > 254 ||
    (input.role != null && ![TeamRole.Admin, TeamRole.Member, TeamRole.Viewer].includes(input.role))
  ) {
    return { success: false, error: "Los datos de la invitación no son válidos." };
  }

  try {
    const data = await serverApiFetch<TeamInvitationResponse>(`/teams/${teamId}/invitations`, {
      method: "POST",
      body: JSON.stringify({
        email: input.email.trim().toLowerCase(),
        role: input.role ?? TeamRole.Member,
      }),
    });
    revalidateTeams();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function revokeInvitationAction(
  teamId: string,
  invitationId: string,
): Promise<TeamActionResult<null>> {
  if (
    typeof teamId !== "string" ||
    !guidPattern.test(teamId) ||
    typeof invitationId !== "string" ||
    !guidPattern.test(invitationId)
  ) {
    return { success: false, error: "El identificador de la invitación no es válido." };
  }

  try {
    await serverApiFetch<void>(`/teams/${teamId}/invitations/${invitationId}`, {
      method: "DELETE",
    });
    revalidateTeams();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function acceptInvitationAction(
  invitationId: string,
): Promise<TeamActionResult<TeamResponse>> {
  if (typeof invitationId !== "string" || !guidPattern.test(invitationId)) {
    return { success: false, error: "El identificador de la invitación no es válido." };
  }

  try {
    const data = await serverApiFetch<TeamResponse>(`/teams/invitations/${invitationId}/accept`, {
      method: "POST",
    });
    revalidateTeams();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function rejectInvitationAction(
  invitationId: string,
): Promise<TeamActionResult<null>> {
  if (typeof invitationId !== "string" || !guidPattern.test(invitationId)) {
    return { success: false, error: "El identificador de la invitación no es válido." };
  }

  try {
    await serverApiFetch<void>(`/teams/invitations/${invitationId}/reject`, {
      method: "POST",
    });
    revalidateTeams();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}
