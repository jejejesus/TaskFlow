"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, Search01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group";
import type { ProjectResponse } from "@/lib/api/projects";
import { canEditTeamContent, type TeamResponse } from "@/lib/api/teams";
import ProjectCard from "./project-card";
import ProjectFormDrawer from "./project-form-drawer";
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
  const [formOpen, setFormOpen] = useState(false);
  const [editingProject, setEditingProject] = useState<ProjectResponse | null>(null);

  const canCreate = !team || canEditTeamContent(team);
  const term = normalize(search);
  const shownProjects = projects.filter((project) => normalize(project.name).includes(term));

  function openForm(project: ProjectResponse | null) {
    setEditingProject(project);
    setFormOpen(true);
  }

  function reload() {
    startTransition(() => router.refresh());
  }

  return (
    <section aria-label="Lista de proyectos" aria-busy={isPending} className="flex flex-1 flex-col">
      <div className="flex items-center justify-between gap-2 py-3">
        <InputGroup className="max-w-72">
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
        {canCreate && (
          <Button onClick={() => openForm(null)}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            <span className="max-sm:sr-only">Crear proyecto</span>
          </Button>
        )}
      </div>

      {projects.length === 0 ? (
        <ProjectsEmpty
          teamName={team?.name}
          onCreate={canCreate ? () => openForm(null) : undefined}
        />
      ) : shownProjects.length === 0 ? (
        <ProjectsNoResults onClear={() => setSearch("")} />
      ) : (
        <ul className="grid gap-4 p-px sm:grid-cols-2 xl:grid-cols-3">
          {shownProjects.map((project) => (
            <li key={project.id}>
              <ProjectCard project={project} onEdit={openForm} onDeleted={reload} />
            </li>
          ))}
        </ul>
      )}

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
