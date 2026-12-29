import { HierarchyIcon } from "@hugeicons/core-free-icons";
import ProgressCount from "@/components/progress-count";
import type { TaskResponse } from "@/lib/api/tasks";

/** Subtareas terminadas y total. No muestra nada si la tarea no tiene. */
export default function SubtaskProgress({
  task,
}: {
  task: Pick<TaskResponse, "subtaskCount" | "completedSubtaskCount">;
}) {
  return (
    <ProgressCount
      icon={HierarchyIcon}
      completed={task.completedSubtaskCount}
      total={task.subtaskCount}
      noun="subtareas terminadas"
    />
  );
}
