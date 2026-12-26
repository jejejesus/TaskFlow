import Link from "next/link";
import LocalDateTime from "@/components/local-datetime";
import ProjectTeamBadge from "@/components/projects-page/project-team-badge";
import { Badge } from "@/components/ui/badge";
import type { ActivityEventResponse } from "@/lib/api/activity";
import { getActivityMessage } from "@/lib/util/activity";
import { activityTypeLabels, DEFAULT_PROJECT_COLOR } from "@/lib/util/constants";

export default function ActivityItem({ event }: { event: ActivityEventResponse }) {
  const { type, actorName, teamId, taskId, projectId, projectName, projectColor, createdAt } =
    event;

  return (
    <article className="flex flex-col gap-2 rounded-lg border p-3">
      <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
        <h2 className="min-w-0 text-sm font-semibold wrap-anywhere">{actorName ?? "Usuario"}</h2>
        <Badge variant="outline">{activityTypeLabels[type] ?? "Otra"}</Badge>
        <span className="text-xs text-muted-foreground">
          <LocalDateTime value={createdAt} withTime />
        </span>
      </div>
      <p className="text-sm wrap-anywhere">{getActivityMessage(event)}</p>
      {(taskId || projectId || teamId) && (
        <div className="flex flex-wrap items-center gap-2">
          {/* Al eliminar la tarea, la API borra su identificador del evento. */}
          {taskId && (
            <Badge variant="outline" render={<Link href={`/tasks/${taskId}`} />}>
              Ver tarea
            </Badge>
          )}
          {projectId && (
            <Badge
              variant="outline"
              className="max-w-full"
              render={<Link href={`/projects/${projectId}`} />}
            >
              <span
                className="size-2 shrink-0 rounded-full"
                style={{ backgroundColor: projectColor ?? DEFAULT_PROJECT_COLOR }}
              />
              <span className="truncate">{projectName ?? "Proyecto"}</span>
            </Badge>
          )}
          {/* Sin equipo puede ser personal o de un equipo eliminado, así que no se indica. */}
          {teamId && <ProjectTeamBadge project={event} />}
        </div>
      )}
    </article>
  );
}
