import { HugeiconsIcon } from "@hugeicons/react";
import { UserIcon, UserMultipleIcon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";
import type { ProjectResponse } from "@/lib/api/projects";

export default function ProjectTeamBadge({
  project,
}: {
  project: Pick<ProjectResponse, "teamId" | "teamName">;
}) {
  return (
    <Badge variant="outline" className="max-w-full">
      <HugeiconsIcon icon={project.teamId ? UserMultipleIcon : UserIcon} strokeWidth={2} />
      <span className="truncate">
        {project.teamId ? (project.teamName ?? "Equipo") : "Personal"}
      </span>
    </Badge>
  );
}
