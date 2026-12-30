"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { AssignableMember, ProjectAssignees } from "@/lib/api/assignees";
import { serverProjects, serverTeams } from "@/lib/api/server";
import { canBeAssigned, type TeamMemberResponse } from "@/lib/api/teams";
import { getUser } from "@/lib/api/users";

function toMember(
  person: Pick<TeamMemberResponse, "userId" | "fullName" | "email" | "profilePhotoUrl">,
): AssignableMember {
  return {
    userId: person.userId,
    name: person.fullName?.trim() || person.email,
    email: person.email,
    profilePhotoUrl: person.profilePhotoUrl,
  };
}

/** Personas asignables en las tareas de un proyecto. */
export async function listProjectAssignees(
  projectId: string,
): Promise<ActionResult<ProjectAssignees>> {
  if (!isGuid(projectId)) return { ok: false, error: "El proyecto no es válido." };

  return toResult(async () => {
    const [project, me] = await Promise.all([serverProjects.get(projectId), getUser.me()]);
    const members = project.teamId ? await serverTeams.members(project.teamId) : null;
    return {
      currentUserId: me.id,
      members: members?.filter(canBeAssigned).map(toMember) ?? null,
      people: members?.map(toMember) ?? [toMember({ ...me, userId: me.id })],
    };
  });
}
