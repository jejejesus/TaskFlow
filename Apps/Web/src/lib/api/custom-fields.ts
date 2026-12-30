export const FIELD_NAME_MAX_LENGTH = 50;
export const FIELD_OPTION_MAX_LENGTH = 100;
export const FIELD_TEXT_MAX_LENGTH = 500;
export const FIELD_LINK_MAX_LENGTH = 2000;
export const MAX_FIELDS_PER_PROJECT = 30;
export const MAX_OPTIONS_PER_FIELD = 50;

export enum CustomFieldType {
  Text = 1,
  Number = 2,
  Date = 3,
  List = 4,
  Checkbox = 5,
  Person = 6,
  Link = 7,
}

export const customFieldTypeLabels: Record<CustomFieldType, string> = {
  [CustomFieldType.Text]: "Texto",
  [CustomFieldType.Number]: "Número",
  [CustomFieldType.Date]: "Fecha",
  [CustomFieldType.List]: "Lista",
  [CustomFieldType.Checkbox]: "Casilla",
  [CustomFieldType.Person]: "Persona",
  [CustomFieldType.Link]: "Enlace",
};

export interface CustomFieldOption {
  id: string;
  name: string;
  /** Tareas y subtareas que la tienen. */
  taskCount: number;
}

/** Campo personalizado de un proyecto. La API los devuelve por posición. */
export interface CustomFieldResponse {
  id: string;
  name: string;
  type: CustomFieldType;
  isRequired: boolean;
  /** Lugar dentro del proyecto, desde 0. */
  position: number;
  /** Tareas y subtareas que tienen valor en él. */
  taskCount: number;
  /** Vacía si no es una lista. */
  options: CustomFieldOption[];
}

export interface CreateCustomFieldRequest {
  name: string;
  type: CustomFieldType;
  isRequired: boolean;
  /** Solo para el tipo lista. */
  options?: string[];
}

export interface UpdateCustomFieldRequest {
  name: string;
  isRequired: boolean;
  position?: number;
  /** Todas, en orden. Las que falten se eliminan. Sin ella, no cambian. */
  options?: { id?: string; name: string }[];
}

/** Valor de un campo en una tarea. Los campos vacíos no llegan. */
export interface CustomFieldValue {
  fieldId: string;
  name: string;
  type: CustomFieldType;
  /** Texto, número, fecha AAAA-MM-DD, true, enlace, o el id de la opción o de la persona. */
  value: string | number | boolean;
  /** Nombre de la opción o de la persona; null en los demás tipos. */
  label: string | null;
}

export interface CustomFieldValueRequest {
  fieldId: string;
  /** Con null, el campo queda vacío. */
  value: string | number | boolean | null;
}

/** Qué pasa con los campos de una tarea al moverla de proyecto. */
export interface TaskMovePreview {
  /** Los que conserva, con los campos del proyecto nuevo. */
  customFields: CustomFieldValue[];
  lostFields: {
    name: string;
    /** null si solo lo pierden sus subtareas. */
    value: CustomFieldValue | null;
    subtaskCount: number;
  }[];
}
