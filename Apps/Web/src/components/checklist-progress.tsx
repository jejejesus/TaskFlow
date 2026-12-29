import { CheckmarkSquare02Icon } from "@hugeicons/core-free-icons";
import ProgressCount from "@/components/progress-count";
import type { TaskResponse } from "@/lib/api/tasks";

/** Avance de todas las listas de verificación de la tarea. No muestra nada si no tiene. */
export default function ChecklistProgress({
  task,
}: {
  task: Pick<TaskResponse, "checklistItemCount" | "completedChecklistItemCount">;
}) {
  return (
    <ProgressCount
      icon={CheckmarkSquare02Icon}
      completed={task.completedChecklistItemCount}
      total={task.checklistItemCount}
      noun="elementos de verificación completados"
    />
  );
}
