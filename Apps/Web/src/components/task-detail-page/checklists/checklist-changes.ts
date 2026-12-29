import type { ChecklistItemResponse, ChecklistResponse } from "@/lib/api/checklists";

/** Cambios que se ven antes de que la API responda. */
export type ChecklistChange =
  | { type: "complete"; checklistId: string; itemId: string; isCompleted: boolean }
  | { type: "move"; checklistId: string; itemId: string; position: number };

export function applyChecklistChange(
  checklists: ChecklistResponse[],
  change: ChecklistChange,
): ChecklistResponse[] {
  return checklists.map((checklist) =>
    checklist.id === change.checklistId
      ? { ...checklist, items: applyItemChange(checklist.items, change) }
      : checklist,
  );
}

function applyItemChange(
  items: ChecklistItemResponse[],
  change: ChecklistChange,
): ChecklistItemResponse[] {
  if (change.type === "complete") {
    return items.map((item) =>
      item.id === change.itemId ? { ...item, isCompleted: change.isCompleted } : item,
    );
  }
  const moved = items.find((item) => item.id === change.itemId);
  if (!moved) return items;
  return items.filter((item) => item !== moved).toSpliced(change.position, 0, moved);
}
