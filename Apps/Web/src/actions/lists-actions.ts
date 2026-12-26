"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  LIST_NAME_MAX_LENGTH,
  type CreateProjectListRequest,
  type ProjectListResponse,
  type UpdateProjectListRequest,
} from "@/lib/api/lists";
import { serverLists } from "@/lib/api/server";

const INVALID = { ok: false, error: "Los datos de la lista no son válidos." } as const;

function parseName(input: { name: string }) {
  const name = typeof input?.name === "string" ? input.name.trim() : "";
  return name && name.length <= LIST_NAME_MAX_LENGTH ? name : null;
}

export async function listProjectLists(
  projectId: string,
): Promise<ActionResult<ProjectListResponse[]>> {
  if (!isGuid(projectId)) return { ok: false, error: "El proyecto no es válido." };
  return toResult(() => serverLists.list(projectId));
}

export async function createProjectList(
  projectId: string,
  input: CreateProjectListRequest,
): Promise<ActionResult<ProjectListResponse>> {
  const name = parseName(input);
  if (!isGuid(projectId) || !name) return INVALID;
  return toResult(() => serverLists.create(projectId, { name }));
}

export async function updateProjectList(
  projectId: string,
  id: string,
  input: UpdateProjectListRequest,
): Promise<ActionResult<ProjectListResponse>> {
  const name = parseName(input);
  const position = input?.position;
  if (
    !isGuid(projectId) ||
    !isGuid(id) ||
    !name ||
    (position !== undefined && !Number.isInteger(position))
  ) {
    return INVALID;
  }
  return toResult(() => serverLists.update(projectId, id, { name, position }));
}

export async function deleteProjectList(
  projectId: string,
  id: string,
): Promise<ActionResult<void>> {
  if (!isGuid(projectId) || !isGuid(id)) return INVALID;
  return toResult(() => serverLists.remove(projectId, id));
}
