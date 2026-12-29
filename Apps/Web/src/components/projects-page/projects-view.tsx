"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, Search01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";
import { canEditTeamContent, type TeamResponse } from "@/lib/api/teams";
import ProjectCard from "./project-card";
import ProjectFormDrawer from "./project-form-drawer";
import ProjectStatusTabs, { getEmptyStatusMessage } from "./project-status-tabs";
import { ProjectsEmpty, ProjectsNoResults } from "./projects-states";

/** Ignora mayúsculas y acentos al comparar. */
function normalize(text: string) {
  return text
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLowerCase()
    .trim();
}

/** Proyectos del espacio elegido; `team` es null en el espacio personal. */
export default function ProjectsView({
  projects,
  team,
}: {
  projects: ProjectResponse[];
  team: TeamResponse | null;
}) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState(ProjectLifecycleStatus.Active);
  const [formOpen, setFormOpen] = useState(false);
  const [editingProject, setEditingProject] = useState<ProjectResponse | null>(null);

  const canCreate = !team || canEditTeamContent(team);
  const term = normalize(search);
  const statusProjects = projects.filter((project) => project.status === status);
  const shownProjects = statusProjects.filter((project) => normalize(project.name).includes(term));

  function openForm(project: ProjectResponse | null) {
    setEditingProject(project);
    setFormOpen(true);
  }

  function reload() {
    startTransition(() => router.refresh());
  }

  return (
    <section aria-label="Lista de proyectos" aria-busy={isPending} className="flex flex-1 flex-col">
      <ProjectStatusTabs
        projects={projects}
        value={status}
        onValueChange={setStatus}
        renderToolbar={(tabs) => (
          <div className="flex flex-wrap items-center justify-between gap-2 pt-3">
            <InputGroup className="min-w-0 flex-1 max-w-72">
              <InputGroupInput
                type="search"
                aria-label="Buscar proyectos por nombre"
                placeholder="Buscar por nombre..."
                value={search}
                onChange={(event) => setSearch(event.target.value)}
              />
              <InputGroupAddon>
                <HugeiconsIcon icon={Search01Icon} />
              </InputGroupAddon>
            </InputGroup>
            {tabs && <div className="mr-auto max-lg:order-last max-lg:basis-full">{tabs}</div>}
            {canCreate && (
              <Button onClick={() => openForm(null)}>
                <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
                <span className="max-sm:sr-only">Crear proyecto</span>
              </Button>
            )}
          </div>
        )}
      >
        {projects.length === 0 ? (
          <ProjectsEmpty
            teamName={team?.name}
            onCreate={canCreate ? () => openForm(null) : undefined}
          />
        ) : statusProjects.length === 0 ? (
          <p className="py-6 text-center text-sm text-muted-foreground">
            {getEmptyStatusMessage(status)}
          </p>
        ) : shownProjects.length === 0 ? (
          <ProjectsNoResults onClear={() => setSearch("")} />
        ) : (
          <ul className="grid gap-4 p-px sm:grid-cols-2 xl:grid-cols-3">
            {shownProjects.map((project) => (
              <li key={project.id}>
                <ProjectCard project={project} onEdit={openForm} onChanged={reload} />
              </li>
            ))}
          </ul>
        )}
      </ProjectStatusTabs>

      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={editingProject}
        defaultTeam={canCreate ? team : null}
        onSaved={reload}
      />
    </section>
  );
}
