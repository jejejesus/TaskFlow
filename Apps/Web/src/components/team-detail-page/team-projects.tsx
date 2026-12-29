"use client";

import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import ProjectCard from "@/components/projects-page/project-card";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import ProjectStatusTabs, {
  getEmptyStatusMessage,
} from "@/components/projects-page/project-status-tabs";
import { Button } from "@/components/ui/button";
import type { ActionResult } from "@/lib/api/action-result";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";
import { canEditTeamContent, type TeamResponse } from "@/lib/api/teams";

/** Proyectos del equipo, sin importar el espacio elegido en la barra lateral. */
export default function TeamProjects({
  team,
  projects,
  onChanged,
}: {
  team: TeamResponse;
  projects: ActionResult<ProjectResponse[]>;
  onChanged: () => void;
}) {
  const [formOpen, setFormOpen] = useState(false);
  const [editingProject, setEditingProject] = useState<ProjectResponse | null>(null);

  const [status, setStatus] = useState(ProjectLifecycleStatus.Active);
  const shownProjects = projects.ok
    ? projects.data.filter((project) => project.status === status)
    : [];

  function openForm(project: ProjectResponse | null) {
    setEditingProject(project);
    setFormOpen(true);
  }

  return (
    <section aria-labelledby="team-projects-title" className="flex flex-col gap-2">
      <div className="flex items-center justify-between gap-2">
        <h2 id="team-projects-title" className="text-lg font-semibold">
          Proyectos
        </h2>
        {canEditTeamContent(team) && (
          <Button onClick={() => openForm(null)}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Crear proyecto
          </Button>
        )}
      </div>
      {!projects.ok ? (
        <p role="alert" className="text-sm text-destructive">
          No se pudieron cargar los proyectos. {projects.error}
        </p>
      ) : projects.data.length === 0 ? (
        <p className="text-sm text-muted-foreground">Este equipo no tiene proyectos.</p>
      ) : (
        <ProjectStatusTabs projects={projects.data} value={status} onValueChange={setStatus}>
          {shownProjects.length === 0 ? (
            <p className="text-sm text-muted-foreground">{getEmptyStatusMessage(status)}</p>
          ) : (
            <ul className="grid gap-4 p-px sm:grid-cols-2 xl:grid-cols-3">
              {shownProjects.map((project) => (
                <li key={project.id}>
                  <ProjectCard project={project} onEdit={openForm} onChanged={onChanged} />
                </li>
              ))}
            </ul>
          )}
        </ProjectStatusTabs>
      )}
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={editingProject}
        defaultTeam={team}
        onSaved={onChanged}
      />
    </section>
  );
}
