import { TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";

/**
 * Lo que conviene confirmar antes de pasar la tarea a ese grupo, o null si no hay nada. Se avisa al
 * terminarla con subtareas abiertas, y al empezarla o terminarla si todavía espera a otra.
 */
export function getStatusWarning(
  task: Pick<
    TaskResponse,
    "status" | "subtaskCount" | "completedSubtaskCount" | "openBlockerCount"
  >,
  group: TaskCurrentStatus,
) {
  if (group === task.status || group === TaskCurrentStatus.Todo) return null;

  const finishing = group === TaskCurrentStatus.Done;
  const subtasks = finishing ? task.subtaskCount - task.completedSubtaskCount : 0;
  const blockers = task.openBlockerCount;
  if (subtasks <= 0 && blockers === 0) return null;

  return {
    title: finishing ? "¿Terminar la tarea?" : "¿Empezar la tarea?",
    description: [
      blockers === 1 && "Todavía espera a 1 tarea sin terminar.",
      blockers > 1 && `Todavía espera a ${blockers} tareas sin terminar.`,
      subtasks === 1 && "Tiene 1 subtarea abierta, que conservará su estatus.",
      subtasks > 1 && `Tiene ${subtasks} subtareas abiertas, que conservarán su estatus.`,
    ]
      .filter(Boolean)
      .join(" "),
    confirmLabel: finishing ? "Terminar tarea" : "Empezar tarea",
  };
}
