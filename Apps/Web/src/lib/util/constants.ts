import { TaskAllowedSortFields, TaskCurrentStatus, TaskPriority } from "../api/tasks";

export const statusLabels: Record<number, string> = {
  [TaskCurrentStatus.Todo]: "Pendiente",
  [TaskCurrentStatus.InProgress]: "En progreso",
  [TaskCurrentStatus.Done]: "Completada",
  [TaskCurrentStatus.Validated]: "Validada",
};

export const statusStyles: Record<number, string> = {
  [TaskCurrentStatus.Todo]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [TaskCurrentStatus.InProgress]: "bg-blue-500/10 text-blue-700 dark:text-blue-400",
  [TaskCurrentStatus.Done]: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  [TaskCurrentStatus.Validated]: "bg-muted text-muted-foreground",
};

export const priorityLabels: Record<number, string> = {
  [TaskPriority.Low]: "Baja",
  [TaskPriority.Medium]: "Media",
  [TaskPriority.High]: "Alta",
  [TaskPriority.Urgent]: "Urgente",
};

export const priorityStyles: Record<number, string> = {
  [TaskPriority.Low]: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  [TaskPriority.Medium]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [TaskPriority.High]: "bg-orange-500/10 text-orange-700 dark:text-orange-400",
  [TaskPriority.Urgent]: "bg-red-500/10 text-red-700 dark:text-white-400",
};

export const taskSortFieldLabels: Record<string, string> = {
  [TaskAllowedSortFields.CreatedAt]: "Fecha de creación",
  [TaskAllowedSortFields.Title]: "Título",
  [TaskAllowedSortFields.DueDate]: "Fecha límite",
  [TaskAllowedSortFields.Priority]: "Prioridad",
  [TaskAllowedSortFields.Status]: "Estatus",
};

/** El primero es el color predeterminado, igual que en la API. */
export const projectColors = [
  { value: "#6366F1", label: "Índigo" },
  { value: "#3B82F6", label: "Azul" },
  { value: "#14B8A6", label: "Turquesa" },
  { value: "#22C55E", label: "Verde" },
  { value: "#EAB308", label: "Amarillo" },
  { value: "#F97316", label: "Naranja" },
  { value: "#EF4444", label: "Rojo" },
  { value: "#EC4899", label: "Rosa" },
];
