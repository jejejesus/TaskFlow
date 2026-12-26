import { Suspense } from "react";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import AuditForbidden from "@/components/team-audit-page/audit-forbidden";
import TeamAudit from "@/components/team-audit-page/team-audit";
import TeamNotFound from "@/components/team-detail-page/team-not-found";
import { getErrorMessage, isGuid } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverTeams } from "@/lib/api/server";
import { TeamRole } from "@/lib/api/teams";

async function AuditData({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!isGuid(id)) return <TeamNotFound />;

  try {
    const [team, members] = await Promise.all([serverTeams.get(id), serverTeams.members(id)]);
    if (team.currentUserRole !== TeamRole.Admin) return <AuditForbidden teamId={id} />;
    return <TeamAudit key={id} team={team} members={members} />;
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return <TeamNotFound />;
    return <ProjectsError message={getErrorMessage(error)} />;
  }
}

export default function TeamAuditPage({ params }: PageProps<"/teams/[id]/audit">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <Suspense fallback={<ProjectsLoading label="Cargando auditoría..." />}>
        <AuditData params={params} />
      </Suspense>
    </main>
  );
}
