"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  CustomFieldType,
  FIELD_NAME_MAX_LENGTH,
  FIELD_OPTION_MAX_LENGTH,
  MAX_OPTIONS_PER_FIELD,
  type CreateCustomFieldRequest,
  type CustomFieldResponse,
  type TaskMovePreview,
  type UpdateCustomFieldRequest,
} from "@/lib/api/custom-fields";
import { serverCustomFields, serverTasks } from "@/lib/api/server";

const INVALID = { ok: false, error: "Los datos del campo no son válidos." } as const;

function parseName(value: unknown, maxLength: number) {
  const name = typeof value === "string" ? value.trim() : "";
  return name && name.length <= maxLength ? name : null;
}

/** Devuelve null si alguna no es válida. */
function parseOptions(options: { id?: string; name: string }[]) {
  if (!Array.isArray(options) || options.length > MAX_OPTIONS_PER_FIELD) return null;
  const parsed = options.map((option) => ({
    id: option?.id,
    name: parseName(option?.name, FIELD_OPTION_MAX_LENGTH),
  }));
  return parsed.every(
    (option): option is { id: string | undefined; name: string } =>
      option.name !== null && (option.id === undefined || isGuid(option.id)),
  )
    ? parsed
    : null;
}

export async function listCustomFields(
  projectId: string,
): Promise<ActionResult<CustomFieldResponse[]>> {
  if (!isGuid(projectId)) return { ok: false, error: "El proyecto no es válido." };
  return toResult(() => serverCustomFields.list(projectId));
}

export async function createCustomField(
  projectId: string,
  input: CreateCustomFieldRequest,
): Promise<ActionResult<CustomFieldResponse>> {
  const name = parseName(input?.name, FIELD_NAME_MAX_LENGTH);
  const options = input?.options && parseOptions(input.options.map((option) => ({ name: option })));
  if (
    !isGuid(projectId) ||
    !name ||
    typeof input.type !== "number" ||
    !(input.type in CustomFieldType) ||
    options === null
  ) {
    return INVALID;
  }
  return toResult(() =>
    serverCustomFields.create(projectId, {
      name,
      type: input.type,
      isRequired: input.isRequired === true,
      options: options?.map((option) => option.name),
    }),
  );
}

export async function updateCustomField(
  projectId: string,
  id: string,
  input: UpdateCustomFieldRequest,
): Promise<ActionResult<CustomFieldResponse>> {
  const name = parseName(input?.name, FIELD_NAME_MAX_LENGTH);
  const options = input?.options && parseOptions(input.options);
  const position = input?.position;
  if (
    !isGuid(projectId) ||
    !isGuid(id) ||
    !name ||
    options === null ||
    (position !== undefined && !Number.isInteger(position))
  ) {
    return INVALID;
  }
  return toResult(() =>
    serverCustomFields.update(projectId, id, {
      name,
      isRequired: input.isRequired === true,
      position,
      options,
    }),
  );
}

export async function deleteCustomField(
  projectId: string,
  id: string,
): Promise<ActionResult<void>> {
  if (!isGuid(projectId) || !isGuid(id)) return INVALID;
  return toResult(() => serverCustomFields.remove(projectId, id));
}

/** Qué campos conserva o pierde la tarea en otro proyecto o, con null, sin proyecto. */
export async function previewTaskMove(
  taskId: string,
  projectId: string | null,
): Promise<ActionResult<TaskMovePreview>> {
  if (!isGuid(taskId) || (projectId !== null && !isGuid(projectId))) {
    return { ok: false, error: "La tarea o el proyecto no son válidos." };
  }
  return toResult(() => serverTasks.movePreview(taskId, projectId));
}
