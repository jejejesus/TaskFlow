import { useRef, useState } from "react";
import {
  ArrowDown01Icon,
  ArrowUp01Icon,
  Delete02Icon,
  Edit03Icon,
} from "@hugeicons/core-free-icons";
import { deleteCustomField } from "@/actions/custom-fields-actions";
import ConfirmPopover from "@/components/confirm-popover";
import IconButton from "@/components/icon-button";
import { customFieldTypeLabels, type CustomFieldResponse } from "@/lib/api/custom-fields";
import { countTasks } from "./count-tasks";

export default function FieldRow({
  projectId,
  field,
  isFirst,
  isLast,
  disabled,
  onEdit,
  onMove,
  onDeleted,
}: {
  projectId: string;
  field: CustomFieldResponse;
  isFirst: boolean;
  isLast: boolean;
  disabled: boolean;
  onEdit: () => void;
  onMove: (step: 1 | -1) => void;
  onDeleted: () => void;
}) {
  const deleteRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const details = [
    customFieldTypeLabels[field.type],
    field.isRequired && "Obligatorio",
    countTasks(field.taskCount),
  ];

  return (
    <div className="flex items-center gap-1 py-1.5 pr-1.5 pl-3">
      <div className="min-w-0 flex-1 text-sm" title={field.name}>
        <p className="truncate">{field.name}</p>
        <p className="text-xs text-muted-foreground">{details.filter(Boolean).join(" · ")}</p>
      </div>
      <IconButton
        icon={ArrowUp01Icon}
        label={`Subir ${field.name}`}
        disabled={disabled || isFirst}
        onClick={() => onMove(-1)}
      />
      <IconButton
        icon={ArrowDown01Icon}
        label={`Bajar ${field.name}`}
        disabled={disabled || isLast}
        onClick={() => onMove(1)}
      />
      <IconButton
        icon={Edit03Icon}
        label={`Editar ${field.name}`}
        disabled={disabled}
        onClick={onEdit}
      />
      <IconButton
        ref={deleteRef}
        icon={Delete02Icon}
        label={`Eliminar ${field.name}`}
        disabled={disabled}
        onClick={() => setConfirmOpen(true)}
      />
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={deleteRef}
        title="¿Eliminar campo?"
        description={
          field.taskCount > 0
            ? `${countTasks(field.taskCount)} ${field.taskCount === 1 ? "perderá" : "perderán"} su valor en "${field.name}". No se puede deshacer.`
            : `"${field.name}" se eliminará de manera permanente. Ninguna tarea tiene un valor en él.`
        }
        confirmLabel="Eliminar"
        onConfirm={() => deleteCustomField(projectId, field.id)}
        onConfirmed={onDeleted}
      />
    </div>
  );
}
