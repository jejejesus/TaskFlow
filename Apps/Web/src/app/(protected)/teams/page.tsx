import { Suspense } from "react";
import { UserGroupIcon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { serverTeams } from "@/lib/api/server";
import { DataError } from "@/components/data-error";
import { TeamsWorkspace } from "@/components/teams-page/teams-workspace";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";

async function TeamsData() {
  try {
    const [teams, invitations] = await Promise.all([
      serverTeams.list(),
      serverTeams.myInvitations(),
    ]);
    return <TeamsWorkspace teams={teams} invitations={invitations} />;
  } catch (error) {
    return <DataError error={error} title="Error al cargar equipos" />;
  }
}

export default function Page() {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={UserGroupIcon} size={30} />
          Equipos
        </h1>
        <p className="text-muted-foreground">
          Colabora con otras personas y comparte proyectos en un mismo espacio.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando equipos...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <TeamsData />
      </Suspense>
    </main>
  );
}
