import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Activity01Icon } from "@hugeicons/core-free-icons";
import ActivityView from "@/components/activity-page/activity-view";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import { toResult } from "@/lib/api/action-result";
import { ActivityEventType, type GetActivityQuery } from "@/lib/api/activity";
import type { ProjectResponse } from "@/lib/api/projects";
import { serverActivity, serverProjects } from "@/lib/api/server";
import type { TeamResponse } from "@/lib/api/teams";
import { getTeams } from "@/lib/api/workspace";

type SearchParams = PageProps<"/activity">["searchParams"];

/** Ignora los valores no válidos de la URL y los equipos o proyectos sin acceso. */
function parseQuery(
  { team, project, type, page }: Awaited<SearchParams>,
  teams: TeamResponse[],
  projects: ProjectResponse[],
): GetActivityQuery {
  const TeamId = teams.find((item) => item.id === team)?.id;
  const ProjectId = projects.find(
    (item) => item.id === project && (!TeamId || item.teamId === TeamId),
  )?.id;
  const Type = Number(type);
  const Page = Number(page);
  return {
    TeamId,
    ProjectId,
    Type: Type in ActivityEventType ? Type : undefined,
    PageSize: 20,
    Page: Number.isInteger(Page) && Page > 0 && Page <= 100_000 ? Page : 1,
  };
}

/** Si la página pedida ya no existe, devuelve la última. */
async function getActivityPage(query: GetActivityQuery) {
  const result = await serverActivity.list(query);
  if (result.totalPages > 0 && result.page > result.totalPages) {
    return serverActivity.list({ ...query, Page: result.totalPages });
  }
  return result;
}

async function ActivityData({ searchParams }: { searchParams: SearchParams }) {
  const [params, teams, projects] = await Promise.all([
    searchParams,
    getTeams(),
    toResult(() => serverProjects.list()),
  ]);
  // Sin estas listas no se pueden validar ni mostrar los filtros.
  if (!teams.ok) return <ProjectsError message={teams.error} />;
  if (!projects.ok) return <ProjectsError message={projects.error} />;

  const query = parseQuery(params, teams.data, projects.data);
  const result = await toResult(() => getActivityPage(query));
  if (!result.ok) return <ProjectsError message={result.error} />;
  return (
    <ActivityView query={query} result={result.data} teams={teams.data} projects={projects.data} />
  );
}

export default function ActivityPage({ searchParams }: PageProps<"/activity">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Activity01Icon} size={30} />
          Actividad
        </h1>
      </header>
      <Suspense fallback={<ProjectsLoading label="Cargando actividad..." />}>
        <ActivityData searchParams={searchParams} />
      </Suspense>
    </main>
  );
}
