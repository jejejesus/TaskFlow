import type { TaskAssigneeResponse } from "./tasks";

/** Integrante del equipo que puede tener tareas asignadas. */
export interface AssignableMember extends TaskAssigneeResponse {
  email: string;
}

export interface ProjectAssignees {
  currentUserId: string;
  /** null si el proyecto es personal: sus tareas siempre son de su dueño. */
  members: AssignableMember[] | null;
  /** A quiénes se puede elegir en un campo: todo el equipo o, si es personal, su dueño. */
  people: AssignableMember[];
}
