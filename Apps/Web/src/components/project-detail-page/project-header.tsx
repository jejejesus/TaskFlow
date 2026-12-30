import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon } from "@hugeicons/core-free-icons";
import ProjectActions from "@/components/projects-page/project-actions";
import ProjectTeamBadge from "@/components/projects-page/project-team-badge";
import ReadOnlyBadge from "@/components/read-only-badge";
import { Badge } from "@/components/ui/badge";
import type { ProjectResponse } from "@/lib/api/projects";

export default function ProjectHeader({
  project,
  onEdit,
  onConfigureStatuses,
  onManageLists,
  onConfigureFields,
  onStatusChanged,
  onDeleted,
}: {
  project: ProjectResponse;
  onEdit: () => void;
  onConfigureStatuses: () => void;
  onManageLists: () => void;
  onConfigureFields: () => void;
  onStatusChanged: () => void;
  onDeleted: () => void;
}) {
  return (
    <header className="flex flex-col gap-2">
      <Link
        href="/projects"
        className="flex w-fit items-center gap-1 text-sm text-muted-foreground hover:text-foreground hover:underline"
      >
        <HugeiconsIcon icon={ArrowLeft01Icon} size={16} strokeWidth={2} />
        Proyectos
      </Link>
      <div className="flex items-start gap-3">
        <span
          className="mt-1.5 size-5 shrink-0 rounded-full"
          style={{ backgroundColor: project.color }}
        />
        <h1 className="min-w-0 text-2xl font-semibold tracking-tight wrap-anywhere">
          {project.name}
        </h1>
        <ProjectActions
          project={project}
          onEdit={onEdit}
          onConfigureStatuses={project.canConfigure ? onConfigureStatuses : undefined}
          onManageLists={onManageLists}
          onConfigureFields={project.canConfigure ? onConfigureFields : undefined}
          onStatusChanged={onStatusChanged}
          onDeleted={onDeleted}
        />
      </div>
      <p className="max-w-3xl text-sm wrap-anywhere whitespace-pre-line text-muted-foreground">
        {project.description || "Sin descripción"}
      </p>
      <div className="flex flex-wrap gap-2">
        <Badge variant="outline" title="Clave del proyecto">
          {project.key}
        </Badge>
        <ProjectTeamBadge project={project} />
        {project.readOnly && <ReadOnlyBadge projectStatus={project.status} />}
      </div>
    </header>
  );
}
