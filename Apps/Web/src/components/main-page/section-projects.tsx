import Link from "next/link";
import CreateProjectButton from "@/components/main-page/create-project-button";
import { ProjectResponse } from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { HugeiconsIcon } from "@hugeicons/react";
import { FolderRemoveIcon } from "@hugeicons/core-free-icons";
import { Spinner } from "@/components/ui/spinner";

export default function Projects({
  projects,
  newProjectTeam = null,
  loading = false,
}: {
  projects: ProjectResponse[];
  newProjectTeam?: TeamResponse | null;
  loading?: boolean;
}) {
  return (
    <section className="flex min-w-0 flex-1 flex-col p-3">
      <div className="pb-3">
        <Link className="font-semibold hover:text-primary hover:underline" href="/projects">
          Proyectos
        </Link>
      </div>
      {loading ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <Spinner />
            </EmptyMedia>
            <EmptyTitle>Cargando proyectos...</EmptyTitle>
          </EmptyHeader>
        </Empty>
      ) : projects.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={FolderRemoveIcon} />
            </EmptyMedia>
            <EmptyTitle>Sin proyectos</EmptyTitle>
            <EmptyDescription>Todavía no tienes ningún proyecto.</EmptyDescription>
          </EmptyHeader>
          <EmptyContent className="flex-row justify-center gap-2">
            <CreateProjectButton defaultTeam={newProjectTeam} />
          </EmptyContent>
        </Empty>
      ) : (
        <ul className="space-y-4">
          {projects.slice(0, 5).map((project) => (
            <li key={project.id} className="flex items-start gap-3">
              <span
                className="mt-1 size-3 shrink-0 rounded-sm"
                style={{ backgroundColor: project.color || "#6366F1" }}
              />
              <div className="min-w-0">
                <Link
                  className="block truncate font-medium hover:underline"
                  href={`/projects/${project.id}?view=kanban`}
                  title={project.name}
                >
                  {project.name}
                </Link>
                <p className="truncate text-sm text-muted-foreground">
                  {project.description || "Sin descripción"}
                </p>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
