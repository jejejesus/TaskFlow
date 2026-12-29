export const MAX_CHECKLISTS_PER_TASK = 10;
export const MAX_CHECKLIST_ITEMS = 100;
export const CHECKLIST_NAME_MAX_LENGTH = 100;
export const CHECKLIST_ITEM_MAX_LENGTH = 500;

export interface ChecklistItemResponse {
  id: string;
  text: string;
  isCompleted: boolean;
  /** Lugar dentro de la lista, desde 0. */
  position: number;
}

/** Lista de verificación de una tarea. La API devuelve las listas y sus elementos por posición. */
export interface ChecklistResponse {
  id: string;
  name: string;
  /** Lugar dentro de la tarea, desde 0. */
  position: number;
  items: ChecklistItemResponse[];
}

export interface UpdateChecklistRequest {
  name: string;
  position?: number;
}

/** Solo cambia lo que lleva. */
export interface UpdateChecklistItemRequest {
  text?: string;
  isCompleted?: boolean;
  position?: number;
}
