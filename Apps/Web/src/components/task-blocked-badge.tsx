import { HugeiconsIcon } from "@hugeicons/react";
import { SquareLock02Icon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";
import { TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";

/** Señala una tarea que espera a otra sin terminar. No muestra nada en los demás casos. */
export default function TaskBlockedBadge({
  task,
}: {
  task: Pick<TaskResponse, "openBlockerCount" | "status">;
}) {
  const { openBlockerCount: count, status } = task;
  if (count === 0 || status === TaskCurrentStatus.Done) return null;

  return (
    <Badge
      className="bg-red-500/10 text-red-700 dark:text-red-400"
      title={`Espera a ${count === 1 ? "1 tarea" : `${count} tareas`} sin terminar`}
    >
      <HugeiconsIcon icon={SquareLock02Icon} strokeWidth={2} />
      Bloqueada
    </Badge>
  );
}
