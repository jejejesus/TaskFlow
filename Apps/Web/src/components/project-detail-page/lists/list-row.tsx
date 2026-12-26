import { useRef, useState } from "react";
import {
  ArrowDown01Icon,
  ArrowUp01Icon,
  Delete02Icon,
  Edit03Icon,
} from "@hugeicons/core-free-icons";
import { deleteProjectList } from "@/actions/lists-actions";
import ConfirmPopover from "@/components/confirm-popover";
import IconButton from "@/components/icon-button";
import type { ProjectListResponse } from "@/lib/api/lists";

export default function ListRow({
  projectId,
  list,
  isFirst,
  isLast,
  disabled,
  onEdit,
  onMove,
  onDeleted,
}: {
  projectId: string;
  list: ProjectListResponse;
  isFirst: boolean;
  isLast: boolean;
  disabled: boolean;
  onEdit: () => void;
  onMove: (step: 1 | -1) => void;
  onDeleted: () => void;
}) {
  const deleteRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  const taskCount = `${list.taskCount} ${list.taskCount === 1 ? "tarea" : "tareas"}`;

  return (
    <div className="flex items-center gap-1 py-1.5 pr-1.5 pl-3">
      <div className="min-w-0 flex-1 text-sm" title={list.name}>
        <p className="truncate">{list.name}</p>
        <p className="text-xs text-muted-foreground">{taskCount}</p>
      </div>
      <IconButton
        icon={ArrowUp01Icon}
        label={`Subir ${list.name}`}
        disabled={disabled || isFirst}
        onClick={() => onMove(-1)}
      />
      <IconButton
        icon={ArrowDown01Icon}
        label={`Bajar ${list.name}`}
        disabled={disabled || isLast}
        onClick={() => onMove(1)}
      />
      <IconButton
        icon={Edit03Icon}
        label={`Renombrar ${list.name}`}
        disabled={disabled}
        onClick={onEdit}
      />
      <IconButton
        ref={deleteRef}
        icon={Delete02Icon}
        label={`Eliminar ${list.name}`}
        disabled={disabled}
        onClick={() => setConfirmOpen(true)}
      />
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={deleteRef}
        title="¿Eliminar lista?"
        description={
          list.taskCount > 0
            ? `"${list.name}" tiene ${taskCount}. No se eliminarán: quedarán en el proyecto, sin lista.`
            : `"${list.name}" se eliminará de manera permanente.`
        }
        confirmLabel="Eliminar"
        onConfirm={() => deleteProjectList(projectId, list.id)}
        onConfirmed={onDeleted}
      />
    </div>
  );
}
