"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import ViewTasks from "@/components/my-tasks-page/tasks-view";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import type { ProjectResponse, ProjectSummaryResponse } from "@/lib/api/projects";
import ProjectHeader from "./project-header";
import StatusesDrawer from "./statuses/statuses-drawer";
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
  const [statusesOpen, setStatusesOpen] = useState(false);
  const [statusesKey, setStatusesKey] = useState(0);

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
      <ProjectHeader
        project={project}
        onEdit={() => setFormOpen(true)}
        onConfigureStatuses={() => setStatusesOpen(true)}
        onDeleted={leave}
      />
      <ProjectSummary summary={summary} />
      <ViewTasks project={project} refreshKey={statusesKey} onTasksChanged={reload} />
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={project}
        onSaved={reload}
      />
      {project.canConfigure && (
        <StatusesDrawer
          projectId={project.id}
          open={statusesOpen}
          onOpenChange={setStatusesOpen}
          onChanged={() => {
            setStatusesKey((current) => current + 1);
            reload();
          }}
        />
      )}
    </>
  );
}
