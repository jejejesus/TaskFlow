import { useId, useState } from "react";
import { Checkbox } from "@/components/ui/checkbox";
import type { ActionResult } from "@/lib/api/action-result";
import { CHECKLIST_ITEM_MAX_LENGTH, type ChecklistItemResponse } from "@/lib/api/checklists";
import { cn } from "@/lib/util/utils";
import RowMenu from "./row-menu";
import TextForm from "./text-form";

export default function ChecklistItem({
  item,
  isFirst,
  isLast,
  readOnly,
  onComplete,
  onMove,
  onRename,
  onDelete,
  onDeleted,
}: {
  item: ChecklistItemResponse;
  isFirst: boolean;
  isLast: boolean;
  readOnly: boolean;
  onComplete: (isCompleted: boolean) => void;
  onMove: (step: 1 | -1) => void;
  /** Devuelve si se guardó. */
  onRename: (text: string) => Promise<boolean>;
  onDelete: () => Promise<ActionResult<void>>;
  onDeleted: () => void;
}) {
  const textId = useId();
  const [editing, setEditing] = useState(false);

  if (editing) {
    return (
      <li className="py-1.5">
        <TextForm
          label="Elemento"
          initialValue={item.text}
          maxLength={CHECKLIST_ITEM_MAX_LENGTH}
          submitLabel="Guardar"
          onCancel={() => setEditing(false)}
          onSubmit={async (text) => {
            const saved = await onRename(text);
            if (saved) setEditing(false);
            return saved;
          }}
        />
      </li>
    );
  }

  return (
    <li className="flex items-start gap-1">
      <label className="flex min-w-0 flex-1 items-start gap-2.5 py-1.5 text-sm">
        <Checkbox
          aria-labelledby={textId}
          checked={item.isCompleted}
          disabled={readOnly}
          onCheckedChange={onComplete}
          className="mt-0.5"
        />
        <span
          id={textId}
          className={cn(
            "min-w-0 wrap-anywhere",
            item.isCompleted && "text-muted-foreground line-through",
          )}
        >
          {item.text}
        </span>
      </label>
      {!readOnly && (
        <RowMenu
          name={item.text}
          editLabel="Editar"
          isFirst={isFirst}
          isLast={isLast}
          onEdit={() => setEditing(true)}
          onMove={onMove}
          deleteTitle="¿Eliminar elemento?"
          deleteDescription={`"${item.text}" se eliminará de manera permanente.`}
          onDelete={onDelete}
          onDeleted={onDeleted}
        />
      )}
    </li>
  );
}
