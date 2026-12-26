"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import ViewTasks from "@/components/my-tasks-page/tasks-view";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import type { ProjectResponse, ProjectSummaryResponse } from "@/lib/api/projects";
import ProjectHeader from "./project-header";
import ProjectSummary from "./project-summary";

export default function ProjectDetail({
  project,
  summary,
}: {
  project: ProjectResponse;
  summary: ProjectSummaryResponse;
}) {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);

  // El encabezado y el resumen vienen del servidor; las tareas se recargan en su propia vista.
  function reload() {
    startTransition(() => router.refresh());
  }

  function leave() {
    startTransition(() => {
      router.replace("/projects");
      router.refresh();
    });
  }

  return (
    <>
      <ProjectHeader project={project} onEdit={() => setFormOpen(true)} onDeleted={leave} />
      <ProjectSummary summary={summary} />
      <ViewTasks project={project} onTasksChanged={reload} />
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={project}
        onSaved={reload}
      />
    </>
  );
}
