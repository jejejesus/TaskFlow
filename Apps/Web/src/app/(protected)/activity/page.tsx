import { Suspense } from "react";
import { Activity01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { DataError } from "@/components/data-error";
import { ActivityFeed } from "@/components/activity/activity-feed";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { serverActivity, serverProjects, serverTeams } from "@/lib/api/server";
import { ActivityEventType, type GetActivityQuery } from "@/lib/api/activity";

type SearchParams = Promise<Record<string, string | string[] | undefined>>;

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function first(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

function positiveInteger(value: string | undefined, fallback: number): number {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : fallback;
}

function guid(value: string | undefined): string | undefined {
  return value && guidPattern.test(value) ? value : undefined;
}

function parseQuery(params: Record<string, string | string[] | undefined>): GetActivityQuery {
  const typeValue = Number(first(params.type));
  const type =
    Number.isInteger(typeValue) && typeValue in ActivityEventType
      ? (typeValue as ActivityEventType)
      : undefined;

  return {
    Page: positiveInteger(first(params.page), 1),
    PageSize: 20,
    TeamId: guid(first(params.teamId)),
    ProjectId: guid(first(params.projectId)),
    Type: type,
  };
}

async function ActivityData({ searchParams }: { searchParams: SearchParams }) {
  const query = parseQuery(await searchParams);

  try {
    const [feed, teams, projects] = await Promise.all([
      serverActivity.list(query),
      serverTeams.list(),
      serverProjects.list(),
    ]);
    return <ActivityFeed feed={feed} query={query} teams={teams} projects={projects} />;
  } catch (error) {
    return <DataError error={error} title="Error al cargar la actividad" />;
  }
}

export const metadata = { title: "Actividad reciente · TaskFlow" };

export default function Page({ searchParams }: { searchParams: SearchParams }) {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Activity01Icon} size={30} />
          Actividad reciente
        </h1>
        <p className="text-muted-foreground">
          Consulta los cambios y novedades de tus equipos y proyectos.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando actividad...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <ActivityData searchParams={searchParams} />
      </Suspense>
    </main>
  );
}
