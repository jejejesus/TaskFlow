"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import ViewTasks from "@/components/my-tasks-page/tasks-view";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import type { ProjectResponse, ProjectSummaryResponse } from "@/lib/api/projects";
import { affectsTasks } from "@/lib/realtime";
import FieldsDrawer from "./fields/fields-drawer";
import ListsDrawer from "./lists/lists-drawer";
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
  const [listsOpen, setListsOpen] = useState(false);
  const [fieldsOpen, setFieldsOpen] = useState(false);
  // Al incrementarse, las tareas se vuelven a pedir con los nuevos estatus, listas, campos o clave.
  const [settingsKey, setSettingsKey] = useState(0);

  useRealtimeRefresh((event) => affectsTasks(event, project.id));

  // El encabezado y el resumen vienen del servidor; las tareas se recargan en su propia vista.
  function reload() {
    startTransition(() => router.refresh());
  }

  function handleSettingsChanged() {
    setSettingsKey((current) => current + 1);
    reload();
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
        onManageLists={() => setListsOpen(true)}
        onConfigureFields={() => setFieldsOpen(true)}
        onStatusChanged={handleSettingsChanged}
        onDeleted={leave}
      />
      <ProjectSummary summary={summary} />
      <ViewTasks project={project} refreshKey={settingsKey} onTasksChanged={reload} />
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={project}
        onSaved={handleSettingsChanged}
      />
      {project.canConfigure && (
        <StatusesDrawer
          projectId={project.id}
          open={statusesOpen}
          onOpenChange={setStatusesOpen}
          onChanged={handleSettingsChanged}
        />
      )}
      {project.canConfigure && (
        <FieldsDrawer
          projectId={project.id}
          open={fieldsOpen}
          onOpenChange={setFieldsOpen}
          onChanged={handleSettingsChanged}
        />
      )}
      {!project.readOnly && (
        <ListsDrawer
          projectId={project.id}
          open={listsOpen}
          onOpenChange={setListsOpen}
          onChanged={handleSettingsChanged}
        />
      )}
    </>
  );
}
