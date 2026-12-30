"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  PROJECT_COLOR_PATTERN,
  PROJECT_DESCRIPTION_MAX_LENGTH,
  PROJECT_KEY_PATTERN,
  PROJECT_NAME_MAX_LENGTH,
  ProjectLifecycleStatus,
  type CreateProjectRequest,
  type ProjectResponse,
} from "@/lib/api/projects";
import { serverProjects, serverTeams } from "@/lib/api/server";
import { canEditTeamContent, type TeamResponse } from "@/lib/api/teams";

/** Equipos donde el usuario puede crear proyectos; el rol Viewer es de solo lectura. */
export async function listTeamsForNewProject(): Promise<ActionResult<TeamResponse[]>> {
  return toResult(async () => {
    const teams = await serverTeams.list();
    return teams.filter(canEditTeamContent);
  });
}

/** Clave libre para un proyecto nuevo con ese nombre. */
export async function suggestProjectKey(
  name: string,
  teamId: string | null,
): Promise<ActionResult<string>> {
  if (
    typeof name !== "string" ||
    name.length > PROJECT_NAME_MAX_LENGTH ||
    (teamId !== null && !isGuid(teamId))
  ) {
    return { ok: false, error: "Los datos del proyecto no son válidos." };
  }
  return toResult(async () => (await serverProjects.suggestKey(name, teamId)).key);
}

/** Crea el proyecto si `id` es null; de lo contrario, lo actualiza sin cambiar su equipo. */
export async function saveProject(
  id: string | null,
  input: CreateProjectRequest,
): Promise<ActionResult<ProjectResponse>> {
  const name = typeof input?.name === "string" ? input.name.trim() : "";
  const description = typeof input?.description === "string" ? input.description.trim() : "";
  const color = input?.color;
  const key = input?.key;
  const teamId = input?.teamId ?? null;

  if (!name) return { ok: false, error: "El nombre del proyecto es obligatorio." };
  if (
    (id !== null && !isGuid(id)) ||
    name.length > PROJECT_NAME_MAX_LENGTH ||
    description.length > PROJECT_DESCRIPTION_MAX_LENGTH ||
    typeof color !== "string" ||
    !PROJECT_COLOR_PATTERN.test(color) ||
    (key !== undefined && (typeof key !== "string" || !PROJECT_KEY_PATTERN.test(key))) ||
    (teamId !== null && !isGuid(teamId))
  ) {
    return { ok: false, error: "Los datos del proyecto no son válidos." };
  }

  const details = { name, key, description: description || null, color };
  return toResult(() =>
    id ? serverProjects.update(id, details) : serverProjects.create({ ...details, teamId }),
  );
}

export async function changeProjectStatus(
  id: string,
  status: ProjectLifecycleStatus,
): Promise<ActionResult<ProjectResponse>> {
  if (!isGuid(id)) return { ok: false, error: "El proyecto no es válido." };
  if (!(status in ProjectLifecycleStatus)) return { ok: false, error: "El estado no es válido." };
  return toResult(() => serverProjects.changeStatus(id, status));
}

/** `includeTrash` confirma que también se eliminan sus tareas que están en la papelera. */
export async function deleteProject(
  id: string,
  includeTrash: boolean,
): Promise<ActionResult<void>> {
  if (!isGuid(id)) return { ok: false, error: "El proyecto no es válido." };
  return toResult(() => serverProjects.remove(id, includeTrash === true));
}
