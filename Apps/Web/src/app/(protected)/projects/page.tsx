import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { FolderKanbanIcon } from "@hugeicons/core-free-icons";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import ProjectsView from "@/components/projects-page/projects-view";
import { toResult } from "@/lib/api/action-result";
import { serverProjects } from "@/lib/api/server";

async function ProjectsData() {
  const result = await toResult(() => serverProjects.list());
  if (!result.ok) return <ProjectsError message={result.error} />;
  return <ProjectsView projects={result.data} />;
}

export default function ProjectsPage() {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={FolderKanbanIcon} size={30} />
          Proyectos
        </h1>
      </header>
      <Suspense fallback={<ProjectsLoading />}>
        <ProjectsData />
      </Suspense>
    </main>
  );
}
