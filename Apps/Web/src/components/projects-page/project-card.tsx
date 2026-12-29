import Link from "next/link";
import ReadOnlyBadge from "@/components/read-only-badge";
import {
  Card,
  CardAction,
  CardContent,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import type { ProjectResponse } from "@/lib/api/projects";
import ProjectActions from "./project-actions";
import ProjectTeamBadge from "./project-team-badge";

export default function ProjectCard({
  project,
  onEdit,
  onChanged,
}: {
  project: ProjectResponse;
  onEdit: (project: ProjectResponse) => void;
  /** Cambió su estado o se eliminó. */
  onChanged: () => void;
}) {
  return (
    <Card className="h-full">
      <CardHeader>
        <CardTitle className="flex min-w-0 items-start gap-2 pt-1">
          <span
            className="mt-1 size-3 shrink-0 rounded-sm"
            style={{ backgroundColor: project.color }}
          />
          <h2 className="min-w-0 wrap-anywhere">
            <Link className="hover:underline" href={`/projects/${project.id}?view=kanban`}>
              {project.name}
            </Link>
          </h2>
        </CardTitle>
        <CardAction>
          <ProjectActions
            project={project}
            onEdit={onEdit}
            onStatusChanged={onChanged}
            onDeleted={onChanged}
          />
        </CardAction>
      </CardHeader>
      <CardContent>
        <p className="line-clamp-3 wrap-anywhere text-muted-foreground">
          {project.description || "Sin descripción"}
        </p>
      </CardContent>
      <CardFooter className="mt-auto flex-wrap gap-2">
        <Badge variant="outline" title="Clave del proyecto">
          {project.key}
        </Badge>
        <ProjectTeamBadge project={project} />
        {project.readOnly && <ReadOnlyBadge projectStatus={project.status} />}
      </CardFooter>
    </Card>
  );
}
