import { Suspense } from "react";
import ProjectDetail from "@/components/project-detail-page/project-detail";
import ProjectNotFound from "@/components/project-detail-page/project-not-found";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import { getErrorMessage, isGuid } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverProjects } from "@/lib/api/server";
import { getTeams, markReadOnlyProjects } from "@/lib/api/workspace";

async function ProjectData({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!isGuid(id)) return <ProjectNotFound />;

  try {
    const [project, summary, teams] = await Promise.all([
      serverProjects.get(id),
      serverProjects.summary(id),
      getTeams(),
    ]);
    const [shownProject] = markReadOnlyProjects([project], teams.ok ? teams.data : []);
    return <ProjectDetail key={id} project={shownProject} summary={summary} />;
  } catch (error) {
    // La API responde 404 tanto si no existe como si pertenece a otra persona.
    if (error instanceof ApiError && (error.status === 404 || error.status === 403)) {
      return <ProjectNotFound />;
    }
    return <ProjectsError message={getErrorMessage(error)} />;
  }
}

export default function ProjectPage({ params }: PageProps<"/projects/[id]">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <Suspense fallback={<ProjectsLoading label="Cargando proyecto..." />}>
        <ProjectData params={params} />
      </Suspense>
    </main>
  );
}
