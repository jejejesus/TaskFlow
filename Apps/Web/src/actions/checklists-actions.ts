"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  CHECKLIST_ITEM_MAX_LENGTH,
  CHECKLIST_NAME_MAX_LENGTH,
  type ChecklistItemResponse,
  type ChecklistResponse,
  type UpdateChecklistItemRequest,
  type UpdateChecklistRequest,
} from "@/lib/api/checklists";
import { serverChecklists } from "@/lib/api/server";

const INVALID = { ok: false, error: "Los datos de la lista no son válidos." } as const;

export async function createChecklist(
  taskId: string,
  name: string,
): Promise<ActionResult<ChecklistResponse>> {
  const text = cleanText(name, CHECKLIST_NAME_MAX_LENGTH);
  if (!isGuid(taskId) || text === null) return INVALID;
  return toResult(() => serverChecklists.create(taskId, text));
}

export async function updateChecklist(
  taskId: string,
  id: string,
  { name, position }: UpdateChecklistRequest,
): Promise<ActionResult<ChecklistResponse>> {
  const text = cleanText(name, CHECKLIST_NAME_MAX_LENGTH);
  if (!isGuid(taskId) || !isGuid(id) || text === null || !isPosition(position)) return INVALID;
  return toResult(() => serverChecklists.update(taskId, id, { name: text, position }));
}

export async function deleteChecklist(taskId: string, id: string): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id)) return INVALID;
  return toResult(() => serverChecklists.remove(taskId, id));
}

export async function addChecklistItem(
  taskId: string,
  id: string,
  text: string,
): Promise<ActionResult<ChecklistItemResponse>> {
  const cleaned = cleanText(text, CHECKLIST_ITEM_MAX_LENGTH);
  if (!isGuid(taskId) || !isGuid(id) || cleaned === null) return INVALID;
  return toResult(() => serverChecklists.addItem(taskId, id, cleaned));
}

export async function updateChecklistItem(
  taskId: string,
  id: string,
  itemId: string,
  { text, isCompleted, position }: UpdateChecklistItemRequest,
): Promise<ActionResult<ChecklistItemResponse>> {
  const cleaned = text === undefined ? undefined : cleanText(text, CHECKLIST_ITEM_MAX_LENGTH);
  if (
    !isGuid(taskId) ||
    !isGuid(id) ||
    !isGuid(itemId) ||
    cleaned === null ||
    (isCompleted !== undefined && typeof isCompleted !== "boolean") ||
    !isPosition(position)
  ) {
    return INVALID;
  }
  return toResult(() =>
    serverChecklists.updateItem(taskId, id, itemId, { text: cleaned, isCompleted, position }),
  );
}

export async function deleteChecklistItem(
  taskId: string,
  id: string,
  itemId: string,
): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id) || !isGuid(itemId)) return INVALID;
  return toResult(() => serverChecklists.removeItem(taskId, id, itemId));
}

/** El texto sin espacios a los lados, o null si no es válido. */
function cleanText(value: unknown, maxLength: number): string | null {
  const text = typeof value === "string" ? value.trim() : "";
  return text && text.length <= maxLength ? text : null;
}

function isPosition(value: unknown): value is number | undefined {
  return (
    value === undefined || (typeof value === "number" && Number.isInteger(value) && value >= 0)
  );
}
