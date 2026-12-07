import { Suspense } from "react";
import { notFound } from "next/navigation";
import { UserGroupIcon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { serverTeams, serverProjects } from "@/lib/api/server";
import { serverUsers } from "@/lib/api/users";
import { ApiError } from "@/lib/api/helper";
import { DataError } from "@/components/data-error";
import { TeamSettings } from "@/components/teams-page/team-settings";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { TeamRole } from "@/lib/api/teams";

type Props = { params: Promise<{ teamSlug: string }> };

async function TeamData({ params }: Props) {
  const { teamSlug } = await params;

  let team;
  try {
    team = await serverTeams.get(teamSlug);
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) notFound();
    if (error instanceof ApiError && error.status === 403) notFound();
    return <DataError error={error} title="Error al cargar el equipo" />;
  }

  let members;
  let invitations;
  let projects;
  try {
    [members, projects] = await Promise.all([
      serverTeams.members(team.id),
      serverProjects.listByTeam(team.id),
    ]);
    invitations =
      team.currentUserRole === TeamRole.Admin ? await serverTeams.invitations(team.id) : [];
  } catch (error) {
    return <DataError error={error} title="Error al cargar el equipo" />;
  }

  let currentUserId = "";
  try {
    const me = await serverUsers.me();
    currentUserId = me.id;
  } catch {
    // La administración de integrantes sigue siendo válida sin el id propio.
  }

  return (
    <TeamSettings
      team={team}
      members={members}
      invitations={invitations}
      projects={projects}
      currentUserId={currentUserId}
    />
  );
}

export default function Page(props: Props) {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={UserGroupIcon} size={30} />
          Configuración del equipo
        </h1>
        <p className="text-muted-foreground">
          Administra los proyectos, integrantes, roles e invitaciones del equipo.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando equipo...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <TeamData {...props} />
      </Suspense>
    </main>
  );
}
