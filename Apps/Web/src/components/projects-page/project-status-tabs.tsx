import type { ReactNode } from "react";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";

const labels: Record<ProjectLifecycleStatus, string> = {
  [ProjectLifecycleStatus.Active]: "Activos",
  [ProjectLifecycleStatus.Archived]: "Archivados",
  [ProjectLifecycleStatus.Closed]: "Cerrados",
};

const statuses = [
  ProjectLifecycleStatus.Active,
  ProjectLifecycleStatus.Archived,
  ProjectLifecycleStatus.Closed,
];

/**
 * Una pestaña por estado; `children` son los proyectos de la elegida. Si todos están activos, no hay
 * pestañas. Con `renderToolbar`, van en la misma fila que otros controles.
 */
export default function ProjectStatusTabs({
  projects,
  value,
  onValueChange,
  renderToolbar = (tabs) => tabs,
  children,
}: {
  projects: ProjectResponse[];
  value: ProjectLifecycleStatus;
  onValueChange: (status: ProjectLifecycleStatus) => void;
  renderToolbar?: (tabs: ReactNode) => ReactNode;
  children: ReactNode;
}) {
  const allActive = projects.every(({ status }) => status === ProjectLifecycleStatus.Active);
  const hasTabs = !allActive || value !== ProjectLifecycleStatus.Active;

  return (
    <Tabs value={value} onValueChange={onValueChange} className="gap-3">
      {renderToolbar(
        hasTabs && (
          <TabsList aria-label="Estado de los proyectos">
            {statuses.map((status) => (
              <TabsTrigger key={status} value={status} className="px-2.5">
                {labels[status]}
                <span className="font-normal text-muted-foreground tabular-nums">
                  {projects.filter((project) => project.status === status).length}
                </span>
              </TabsTrigger>
            ))}
          </TabsList>
        ),
      )}
      {hasTabs ? <TabsContent value={value}>{children}</TabsContent> : children}
    </Tabs>
  );
}

/** Texto para cuando no hay proyectos archivados o cerrados. */
export function getEmptyStatusMessage(status: ProjectLifecycleStatus) {
  return `No hay proyectos ${labels[status].toLowerCase()}.`;
}
