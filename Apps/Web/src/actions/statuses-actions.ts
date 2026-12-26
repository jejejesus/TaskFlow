"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import { PROJECT_COLOR_PATTERN } from "@/lib/api/projects";
import { serverStatuses } from "@/lib/api/server";
import {
  STATUS_NAME_MAX_LENGTH,
  type CreateProjectStatusRequest,
  type ProjectStatusResponse,
  type UpdateProjectStatusRequest,
} from "@/lib/api/statuses";
import { taskBoardStatuses } from "@/lib/api/tasks";

const INVALID = { ok: false, error: "Los datos del estatus no son válidos." } as const;

function parseDetails(input: { name: string; color: string }) {
  const name = typeof input?.name === "string" ? input.name.trim() : "";
  const color = input?.color;
  if (
    !name ||
    name.length > STATUS_NAME_MAX_LENGTH ||
    typeof color !== "string" ||
    !PROJECT_COLOR_PATTERN.test(color)
  ) {
    return null;
  }
  return { name, color };
}

export async function listProjectStatuses(
  projectId: string,
): Promise<ActionResult<ProjectStatusResponse[]>> {
  if (!isGuid(projectId)) return { ok: false, error: "El proyecto no es válido." };
  return toResult(() => serverStatuses.list(projectId));
}

export async function createProjectStatus(
  projectId: string,
  input: CreateProjectStatusRequest,
): Promise<ActionResult<ProjectStatusResponse>> {
  const details = parseDetails(input);
  if (!isGuid(projectId) || !details || !taskBoardStatuses.includes(input.group)) return INVALID;
  return toResult(() => serverStatuses.create(projectId, { ...details, group: input.group }));
}

export async function updateProjectStatus(
  projectId: string,
  id: string,
  input: UpdateProjectStatusRequest,
): Promise<ActionResult<ProjectStatusResponse>> {
  const details = parseDetails(input);
  const position = input?.position;
  if (
    !isGuid(projectId) ||
    !isGuid(id) ||
    !details ||
    (position !== undefined && !Number.isInteger(position))
  ) {
    return INVALID;
  }
  return toResult(() => serverStatuses.update(projectId, id, { ...details, position }));
}

/** `moveTo` es el estatus que recibe las tareas; solo hace falta si las hay. */
export async function deleteProjectStatus(
  projectId: string,
  id: string,
  moveTo: string | null,
): Promise<ActionResult<void>> {
  if (!isGuid(projectId) || !isGuid(id) || (moveTo !== null && !isGuid(moveTo))) return INVALID;
  return toResult(() => serverStatuses.remove(projectId, id, moveTo));
}
