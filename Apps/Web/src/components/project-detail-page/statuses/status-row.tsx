import { useRef, useState } from "react";
import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";
import {
  ArrowDown01Icon,
  ArrowUp01Icon,
  Delete02Icon,
  Edit03Icon,
} from "@hugeicons/core-free-icons";
import { deleteProjectStatus } from "@/actions/statuses-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { StatusLabel } from "@/components/status-label";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { ProjectStatusResponse } from "@/lib/api/statuses";
import { TaskCurrentStatus } from "@/lib/api/tasks";

export default function StatusRow({
  projectId,
  status,
  others,
  isFirst,
  isLast,
  disabled,
  onEdit,
  onMove,
  onDeleted,
}: {
  projectId: string;
  status: ProjectStatusResponse;
  /** Los demás estatus del proyecto, que pueden recibir sus tareas. */
  others: ProjectStatusResponse[];
  isFirst: boolean;
  isLast: boolean;
  disabled: boolean;
  onEdit: () => void;
  onMove: (step: 1 | -1) => void;
  onDeleted: () => void;
}) {
  const deleteRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [moveTo, setMoveTo] = useState<string | null>(null);

  const isRequired =
    status.group !== TaskCurrentStatus.InProgress &&
    !others.some((other) => other.group === status.group);
  const taskCount = `${status.taskCount} ${status.taskCount === 1 ? "tarea" : "tareas"}`;
  const target = others.find((other) => other.id === moveTo);

  return (
    <div className="flex items-center gap-1 py-1.5 pr-1.5 pl-3">
      <div className="min-w-0 flex-1 text-sm" title={status.name}>
        <StatusLabel {...status} />
        <p className="pl-3.5 text-xs text-muted-foreground">{taskCount}</p>
      </div>
      <RowButton
        icon={ArrowUp01Icon}
        label={`Subir ${status.name}`}
        disabled={disabled || isFirst}
        onClick={() => onMove(-1)}
      />
      <RowButton
        icon={ArrowDown01Icon}
        label={`Bajar ${status.name}`}
        disabled={disabled || isLast}
        onClick={() => onMove(1)}
      />
      <RowButton
        icon={Edit03Icon}
        label={`Editar ${status.name}`}
        disabled={disabled}
        onClick={onEdit}
      />
      <RowButton
        ref={deleteRef}
        icon={Delete02Icon}
        label={`Eliminar ${status.name}`}
        title={isRequired ? "El proyecto necesita al menos un estatus en este grupo" : undefined}
        disabled={disabled || isRequired}
        onClick={() => {
          setMoveTo(null);
          setConfirmOpen(true);
        }}
      />
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={deleteRef}
        title="¿Eliminar estatus?"
        description={
          status.taskCount > 0
            ? `"${status.name}" tiene ${taskCount}. Elige a cuál pasarán.`
            : `"${status.name}" se eliminará de manera permanente.`
        }
        confirmLabel="Eliminar"
        confirmDisabled={status.taskCount > 0 && !target}
        onConfirm={() => deleteProjectStatus(projectId, status.id, target?.id ?? null)}
        onConfirmed={onDeleted}
      >
        {status.taskCount > 0 && (
          <Field>
            <FieldLabel htmlFor="status-target">Pasar las tareas a</FieldLabel>
            <Select value={moveTo} onValueChange={setMoveTo}>
              <SelectTrigger id="status-target" className="w-full">
                <SelectValue>
                  {target ? <StatusLabel {...target} /> : "Elige un estatus"}
                </SelectValue>
              </SelectTrigger>
              <SelectContent>
                <SelectGroup>
                  {others.map((other) => (
                    <SelectItem key={other.id} value={other.id}>
                      <StatusLabel {...other} />
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>
        )}
      </ConfirmPopover>
    </div>
  );
}

function RowButton({
  icon,
  label,
  ...props
}: { icon: IconSvgElement; label: string } & React.ComponentProps<typeof Button>) {
  return (
    <Button variant="ghost" size="icon" aria-label={label} {...props}>
      <HugeiconsIcon icon={icon} strokeWidth={2} />
    </Button>
  );
}
