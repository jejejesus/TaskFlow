import { useId, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import {
  addChecklistItem,
  deleteChecklist,
  deleteChecklistItem,
  updateChecklist,
  updateChecklistItem,
} from "@/actions/checklists-actions";
import { Button } from "@/components/ui/button";
import {
  CHECKLIST_ITEM_MAX_LENGTH,
  CHECKLIST_NAME_MAX_LENGTH,
  MAX_CHECKLIST_ITEMS,
  type ChecklistResponse,
} from "@/lib/api/checklists";
import ProgressBar from "../progress-bar";
import ChecklistItem from "./checklist-item";
import type { SaveChecklist } from "./checklists-section";
import RowMenu from "./row-menu";
import TextForm from "./text-form";

export default function Checklist({
  taskId,
  checklist,
  isFirst,
  isLast,
  readOnly,
  onSave,
  onDeleted,
}: {
  taskId: string;
  checklist: ChecklistResponse;
  isFirst: boolean;
  isLast: boolean;
  readOnly: boolean;
  onSave: SaveChecklist;
  /** Se eliminó la lista o uno de sus elementos. */
  onDeleted: () => void;
}) {
  const titleId = useId();
  const [renaming, setRenaming] = useState(false);
  const [adding, setAdding] = useState(false);

  const { id, name, position, items } = checklist;
  const completed = items.filter((item) => item.isCompleted).length;
  const isFull = items.length >= MAX_CHECKLIST_ITEMS;

  return (
    <div className="flex min-w-0 flex-col gap-2 rounded-lg border p-3">
      {renaming ? (
        <TextForm
          label="Nombre de la lista"
          initialValue={name}
          maxLength={CHECKLIST_NAME_MAX_LENGTH}
          submitLabel="Guardar"
          onCancel={() => setRenaming(false)}
          onSubmit={async (next) => {
            const saved = await onSave(() => updateChecklist(taskId, id, { name: next }));
            if (saved) setRenaming(false);
            return saved;
          }}
        />
      ) : (
        <div className="flex items-start justify-between gap-2">
          <h3 id={titleId} className="min-w-0 pt-1 text-sm font-medium wrap-anywhere">
            {name}
          </h3>
          {!readOnly && (
            <RowMenu
              name={name}
              editLabel="Renombrar"
              isFirst={isFirst}
              isLast={isLast}
              onEdit={() => setRenaming(true)}
              onMove={(step) =>
                void onSave(() => updateChecklist(taskId, id, { name, position: position + step }))
              }
              deleteTitle="¿Eliminar lista?"
              deleteDescription={
                items.length > 0
                  ? `"${name}" y sus elementos se eliminarán de manera permanente.`
                  : `"${name}" se eliminará de manera permanente.`
              }
              onDelete={() => deleteChecklist(taskId, id)}
              onDeleted={onDeleted}
            />
          )}
        </div>
      )}
      {items.length > 0 && (
        <>
          <ProgressBar label={`Avance de ${name}`} completed={completed} total={items.length} />
          <ul aria-label={name} className="flex flex-col">
            {items.map((item, index) => (
              <ChecklistItem
                key={item.id}
                item={item}
                isFirst={index === 0}
                isLast={index === items.length - 1}
                readOnly={readOnly}
                onComplete={(isCompleted) =>
                  void onSave(() => updateChecklistItem(taskId, id, item.id, { isCompleted }), {
                    type: "complete",
                    checklistId: id,
                    itemId: item.id,
                    isCompleted,
                  })
                }
                onMove={(step) =>
                  void onSave(
                    () => updateChecklistItem(taskId, id, item.id, { position: index + step }),
                    {
                      type: "move",
                      checklistId: id,
                      itemId: item.id,
                      position: index + step,
                    },
                  )
                }
                onRename={(text) =>
                  onSave(() => updateChecklistItem(taskId, id, item.id, { text }))
                }
                onDelete={() => deleteChecklistItem(taskId, id, item.id)}
                onDeleted={onDeleted}
              />
            ))}
          </ul>
        </>
      )}
      {items.length === 0 && !adding && (
        <p className="text-sm text-muted-foreground">Sin elementos</p>
      )}
      {!readOnly &&
        (isFull ? (
          <p className="text-sm text-muted-foreground">
            La lista llegó al máximo de {MAX_CHECKLIST_ITEMS} elementos.
          </p>
        ) : adding ? (
          // Sigue abierto para agregar varios seguidos.
          <TextForm
            label="Nuevo elemento"
            maxLength={CHECKLIST_ITEM_MAX_LENGTH}
            submitLabel="Agregar"
            cancelLabel="Listo"
            onCancel={() => setAdding(false)}
            onSubmit={(text) => onSave(() => addChecklistItem(taskId, id, text))}
          />
        ) : (
          <Button
            variant="ghost"
            size="sm"
            className="self-start"
            aria-label={`Agregar elemento a ${name}`}
            onClick={() => setAdding(true)}
          >
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Agregar elemento
          </Button>
        ))}
    </div>
  );
}
