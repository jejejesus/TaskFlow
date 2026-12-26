"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { AuditAction, type AuditLogResponse, type GetAuditLogsQuery } from "@/lib/api/audit";
import type { PagedResponse } from "@/lib/api/helper";
import { serverTeams } from "@/lib/api/server";
import {
  isTeamRole,
  TEAM_DESCRIPTION_MAX_LENGTH,
  TEAM_NAME_MAX_LENGTH,
  type CreateTeamInvitationRequest,
  type SaveTeamRequest,
  type TeamInvitationResponse,
  type TeamMemberResponse,
  type TeamResponse,
  type TeamRole,
} from "@/lib/api/teams";

const INVALID_TEAM = { ok: false as const, error: "El equipo no es válido." };
const INVALID_MEMBER = { ok: false as const, error: "El integrante no es válido." };
const INVALID_ROLE = { ok: false as const, error: "El rol no es válido." };
const INVALID_INVITATION = { ok: false as const, error: "La invitación no es válida." };

/** Crea el equipo si `id` es null; de lo contrario, lo actualiza. */
export async function saveTeam(
  id: string | null,
  input: SaveTeamRequest,
): Promise<ActionResult<TeamResponse>> {
  const name = typeof input?.name === "string" ? input.name.trim() : "";
  const description = typeof input?.description === "string" ? input.description.trim() : "";

  if (!name) return { ok: false, error: "El nombre del equipo es obligatorio." };
  if (
    (id !== null && !isGuid(id)) ||
    name.length > TEAM_NAME_MAX_LENGTH ||
    description.length > TEAM_DESCRIPTION_MAX_LENGTH
  ) {
    return { ok: false, error: "Los datos del equipo no son válidos." };
  }

  const request = { name, description: description || null };
  return toResult(() => (id ? serverTeams.update(id, request) : serverTeams.create(request)));
}

export async function deleteTeam(id: string): Promise<ActionResult<void>> {
  if (!isGuid(id)) return INVALID_TEAM;
  return toResult(() => serverTeams.remove(id));
}

export async function changeMemberRole(
  teamId: string,
  userId: string,
  role: TeamRole,
): Promise<ActionResult<TeamMemberResponse>> {
  if (!isGuid(teamId)) return INVALID_TEAM;
  if (!isGuid(userId)) return INVALID_MEMBER;
  if (!isTeamRole(role)) return INVALID_ROLE;
  return toResult(() => serverTeams.changeMemberRole(teamId, userId, role));
}

export async function removeMember(teamId: string, userId: string): Promise<ActionResult<void>> {
  if (!isGuid(teamId)) return INVALID_TEAM;
  if (!isGuid(userId)) return INVALID_MEMBER;
  return toResult(() => serverTeams.removeMember(teamId, userId));
}

export async function inviteToTeam(
  teamId: string,
  input: CreateTeamInvitationRequest,
): Promise<ActionResult<TeamInvitationResponse>> {
  const email = typeof input?.email === "string" ? input.email.trim() : "";
  const role = input?.role;

  if (!isGuid(teamId)) return INVALID_TEAM;
  if (!email) return { ok: false, error: "El correo es obligatorio." };
  if (!isTeamRole(role)) return INVALID_ROLE;
  return toResult(() => serverTeams.invite(teamId, { email, role }));
}

export async function revokeInvitation(
  teamId: string,
  invitationId: string,
): Promise<ActionResult<void>> {
  if (!isGuid(teamId)) return INVALID_TEAM;
  if (!isGuid(invitationId)) return INVALID_INVITATION;
  return toResult(() => serverTeams.revokeInvitation(teamId, invitationId));
}

export async function acceptInvitation(invitationId: string): Promise<ActionResult<TeamResponse>> {
  if (!isGuid(invitationId)) return INVALID_INVITATION;
  return toResult(() => serverTeams.acceptInvitation(invitationId));
}

export async function rejectInvitation(invitationId: string): Promise<ActionResult<void>> {
  if (!isGuid(invitationId)) return INVALID_INVITATION;
  return toResult(() => serverTeams.rejectInvitation(invitationId));
}

export async function listTeamAudit(
  teamId: string,
  input: GetAuditLogsQuery,
): Promise<ActionResult<PagedResponse<AuditLogResponse>>> {
  if (!isGuid(teamId)) return INVALID_TEAM;

  const { Page = 1, Action, ActorUserId, From, To } = input ?? {};
  const isDate = (value: unknown) =>
    value === undefined || (typeof value === "string" && !Number.isNaN(Date.parse(value)));
  if (
    !Number.isInteger(Page) ||
    Page < 1 ||
    (Action !== undefined && !(Action in AuditAction)) ||
    (ActorUserId !== undefined && !isGuid(ActorUserId)) ||
    !isDate(From) ||
    !isDate(To)
  ) {
    return { ok: false, error: "Los filtros no son válidos." };
  }

  return toResult(() =>
    serverTeams.auditLogs(teamId, { Page, PageSize: 20, Action, ActorUserId, From, To }),
  );
}
