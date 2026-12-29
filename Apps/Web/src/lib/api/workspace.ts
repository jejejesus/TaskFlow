import "server-only";

import { cache } from "react";
import { cookies } from "next/headers";
import { toResult, type ActionResult } from "./action-result";
import { isInactive, type ProjectResponse } from "./projects";
import { serverProjects, serverTeams } from "./server";
import type { TaskResponse } from "./tasks";
import { canEditTeamContent, TeamRole, type TeamResponse, type Workspace } from "./teams";

/** Guarda el id del equipo elegido; no existe en el espacio personal. */
export const WORKSPACE_COOKIE = "workspace";

export const getTeams = cache(() => toResult(() => serverTeams.list()));

/** Si la persona ya no pertenece al equipo guardado, se usa el espacio personal. */
export const getWorkspace = cache(async (): Promise<ActionResult<Workspace>> => {
  const teamId = (await cookies()).get(WORKSPACE_COOKIE)?.value;
  const teams = await getTeams();
  if (!teams.ok) return teams;

  const current = teams.data.find((team) => team.id === teamId) ?? null;
  return { ok: true, data: { teams: teams.data, current } };
});

/** Proyectos del espacio elegido, también los archivados y los cerrados. */
export const getWorkspaceProjects = cache(async (): Promise<ActionResult<ProjectResponse[]>> => {
  const workspace = await getWorkspace();
  if (!workspace.ok) return workspace;

  const { teams, current } = workspace.data;
  return toResult(async () => {
    const projects = current
      ? await serverProjects.listByTeam(current.id)
      : (await serverProjects.list()).filter((project) => project.teamId === null);
    return markReadOnlyProjects(projects, teams);
  });
});

export function markReadOnlyProjects(
  projects: ProjectResponse[],
  teams: TeamResponse[],
): ProjectResponse[] {
  const readOnlyTeams = new Set(
    teams.filter((team) => !canEditTeamContent(team)).map((team) => team.id),
  );
  const adminTeams = new Set(
    teams.filter((team) => team.currentUserRole === TeamRole.Admin).map((team) => team.id),
  );
  return projects.map((project) => {
    const canManage = project.teamId === null || !readOnlyTeams.has(project.teamId);
    const inactive = isInactive(project.status);
    return {
      ...project,
      readOnly: !canManage || inactive,
      canManage,
      canConfigure: !inactive && (project.teamId === null || adminTeams.has(project.teamId)),
    };
  });
}

/**
 * Proyectos de los equipos donde la persona es Lector. Las tareas no traen el equipo ni el rol, así que se relacionan por su proyecto. Si algo falla,
 * se muestran como editables: la API valida el permiso de todos modos.
 */
export async function getReadOnlyProjectIds(): Promise<Set<string>> {
  const teams = await getTeams();
  if (!teams.ok) return new Set();

  const projects = await Promise.all(
    teams.data
      .filter((team) => !canEditTeamContent(team))
      .map((team) => serverProjects.listByTeam(team.id).catch(() => [])),
  );
  return new Set(projects.flat().map((project) => project.id));
}

export function markReadOnlyTasks(
  tasks: TaskResponse[],
  readOnlyProjects: Set<string>,
): TaskResponse[] {
  return tasks.map((task) => ({
    ...task,
    readOnly:
      isInactive(task.projectStatus) ||
      (task.projectId !== null && readOnlyProjects.has(task.projectId)),
  }));
}
