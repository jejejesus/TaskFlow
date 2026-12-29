import type { RelatedTaskResponse } from "./dependencies";

/** Un vínculo, visto desde la tarea que se consulta. */
export enum TaskLinkType {
  RelatedTo = 1,
  /** Esta tarea repite a la otra. */
  DuplicateOf = 2,
  /** La otra tarea repite a esta. */
  DuplicatedBy = 3,
}

export const linkTypeLabels: Record<TaskLinkType, string> = {
  [TaskLinkType.RelatedTo]: "Relacionada con",
  [TaskLinkType.DuplicateOf]: "Duplicada de",
  [TaskLinkType.DuplicatedBy]: "Original de",
};

export interface TaskLinkResponse {
  id: string;
  type: TaskLinkType;
  /** La otra tarea. */
  task: RelatedTaskResponse;
}
