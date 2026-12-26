import { Suspense } from "react";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import TeamDetail from "@/components/team-detail-page/team-detail";
import TeamNotFound from "@/components/team-detail-page/team-not-found";
import { getErrorMessage, isGuid, toResult } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverProjects, serverTeams } from "@/lib/api/server";
import { TeamRole } from "@/lib/api/teams";
import { getUser } from "@/lib/api/users";
import { markReadOnlyProjects } from "@/lib/api/workspace";

async function TeamData({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!isGuid(id)) return <TeamNotFound />;

  try {
    const [team, projects, members, me] = await Promise.all([
      serverTeams.get(id),
      toResult(() => serverProjects.listByTeam(id)),
      serverTeams.members(id),
      getUser.me(),
    ]);
    const invitations =
      team.currentUserRole === TeamRole.Admin ? await serverTeams.invitations(id) : null;
    return (
      <TeamDetail
        key={id}
        team={team}
        projects={
          projects.ok ? { ok: true, data: markReadOnlyProjects(projects.data, [team]) } : projects
        }
        members={members}
        invitations={invitations}
        currentUserId={me.id}
      />
    );
  } catch (error) {
    // La API responde 404 tanto si no existe como si la persona no es integrante.
    if (error instanceof ApiError && error.status === 404) return <TeamNotFound />;
    return <ProjectsError message={getErrorMessage(error)} />;
  }
}

export default function TeamPage({ params }: PageProps<"/teams/[id]">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <Suspense fallback={<ProjectsLoading label="Cargando equipo..." />}>
        <TeamData params={params} />
      </Suspense>
    </main>
  );
}
