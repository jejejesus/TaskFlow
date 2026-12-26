import { Badge } from "@/components/ui/badge";
import type { StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";

/** El color va en un punto, y no en el texto, para que cualquiera se lea bien. */
export function StatusLabel({ name, color }: Pick<StatusOption, "name" | "color">) {
  return (
    <span className="flex min-w-0 items-center gap-1.5">
      <span className="size-2 shrink-0 rounded-full" style={{ backgroundColor: color }} />
      <span className="truncate">{name}</span>
    </span>
  );
}

export function TaskStatusBadge({
  task,
}: {
  task: Pick<TaskResponse, "statusName" | "statusColor">;
}) {
  return (
    <Badge variant="outline" className="max-w-48 shrink" title={task.statusName}>
      <StatusLabel name={task.statusName} color={task.statusColor} />
    </Badge>
  );
}
