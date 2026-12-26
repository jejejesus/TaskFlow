import { TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";

/** Días de anticipación con los que una tarea se considera próxima a vencer. */
const DUE_SOON_DAYS = 2;
const DAY_IN_MS = 24 * 60 * 60 * 1000;

export type DueStatus = { type: "overdue" | "soon"; label: string };

/** Número de día según la zona horaria local, sin que influya el horario de verano. */
export function getLocalDay(date: Date): number {
  return Date.UTC(date.getFullYear(), date.getMonth(), date.getDate()) / DAY_IN_MS;
}

/** Indica si la tarea está vencida o por vencer. `today` es el resultado de `getLocalDay`. */
export function getDueStatus(
  task: Pick<TaskResponse, "dueDate" | "status">,
  today: number,
): DueStatus | null {
  if (!task.dueDate || task.status === TaskCurrentStatus.Done) return null;

  const daysLeft = getLocalDay(new Date(task.dueDate)) - today;
  if (daysLeft < 0) return { type: "overdue", label: "Vencida" };
  if (daysLeft === 0) return { type: "soon", label: "Vence hoy" };
  if (daysLeft === 1) return { type: "soon", label: "Vence mañana" };
  if (daysLeft <= DUE_SOON_DAYS) return { type: "soon", label: `Vence en ${daysLeft} días` };
  return null;
}
