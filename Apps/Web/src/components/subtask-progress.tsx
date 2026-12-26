import { HugeiconsIcon } from "@hugeicons/react";
import { HierarchyIcon } from "@hugeicons/core-free-icons";
import type { TaskResponse } from "@/lib/api/tasks";

/** Subtareas terminadas y total. No muestra nada si la tarea no tiene. */
export default function SubtaskProgress({
  task,
}: {
  task: Pick<TaskResponse, "subtaskCount" | "completedSubtaskCount">;
}) {
  if (task.subtaskCount === 0) return null;
  const label = `${task.completedSubtaskCount} de ${task.subtaskCount} subtareas terminadas`;

  return (
    <span
      role="img"
      aria-label={label}
      title={label}
      className="flex w-fit items-center gap-1 text-xs text-muted-foreground tabular-nums"
    >
      <HugeiconsIcon icon={HierarchyIcon} size={14} className="shrink-0" />
      {task.completedSubtaskCount}/{task.subtaskCount}
    </span>
  );
}
