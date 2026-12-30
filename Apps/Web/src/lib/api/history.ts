import type { CustomFieldType } from "./custom-fields";

/** Datos de la tarea que guarda el historial. */
export enum TaskField {
  Title = 1,
  Description = 2,
  Status = 3,
  Priority = 4,
  DueDate = 5,
  Project = 6,
  List = 7,
  ParentTask = 8,
  Assignees = 9,
  WaitsFor = 10,
  Blocks = 11,
  RelatedTo = 12,
  DuplicateOf = 13,
  DuplicatedBy = 14,
  CustomField = 15,
}

export interface TaskFieldChangeResponse {
  field: TaskField;
  /** Texto, salvo la fecha límite, en ISO 8601, y la prioridad, que es su número. */
  oldValue: string | null;
  newValue: string | null;
  /** El valor es de un equipo al que la persona no pertenece, así que no llega. */
  oldValueHidden: boolean;
  newValueHidden: boolean;
  /** Nombre que tenía el campo personalizado, y su tipo; null en los demás datos. */
  customFieldName: string | null;
  customFieldType: CustomFieldType | null;
}

/** Lo que una persona cambió en una misma edición. */
export interface TaskHistoryEntryResponse {
  id: string;
  userId: string;
  /** Nombre o, si no lo tiene, correo. */
  userName: string;
  userPhotoUrl: string | null;
  createdAt: string;
  changes: TaskFieldChangeResponse[];
}

export interface TaskHistoryPageResponse {
  /** De la más reciente a la más antigua. */
  items: TaskHistoryEntryResponse[];
  /** Pide las anteriores; null si no hay más. */
  nextCursor: string | null;
}
