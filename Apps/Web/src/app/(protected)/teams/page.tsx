import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserGroupIcon } from "@hugeicons/core-free-icons";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import TeamsView from "@/components/teams-page/teams-view";
import { toResult } from "@/lib/api/action-result";
import { serverTeams } from "@/lib/api/server";

async function TeamsData() {
  const [teams, invitations] = await Promise.all([
    toResult(() => serverTeams.list()),
    toResult(() => serverTeams.myInvitations()),
  ]);
  if (!teams.ok) return <ProjectsError message={teams.error} />;
  return <TeamsView teams={teams.data} invitations={invitations} />;
}

export default function TeamsPage() {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={UserGroupIcon} size={30} />
          Equipos
        </h1>
      </header>
      <Suspense fallback={<ProjectsLoading label="Cargando equipos..." />}>
        <TeamsData />
      </Suspense>
    </main>
  );
}
