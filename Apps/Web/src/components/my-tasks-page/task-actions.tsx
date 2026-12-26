"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  ArrowDataTransferHorizontalIcon,
  Copy02Icon,
  Delete02Icon,
  Edit03Icon,
  MoreVerticalIcon,
} from "@hugeicons/core-free-icons";
import { deleteTask, saveTask } from "@/actions/tasks-actions";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuSub,
  DropdownMenuSubContent,
  DropdownMenuSubTrigger,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { StatusLabel } from "@/components/status-label";
import {
  Popover,
  PopoverContent,
  PopoverDescription,
  PopoverHeader,
  PopoverTitle,
} from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { useStatusOptions } from "@/hooks/use-status-options";
import { getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import { TASK_TITLE_MAX_LENGTH, type TaskResponse } from "@/lib/api/tasks";

type Confirmation = "duplicate" | "delete";

const COPY_SUFFIX = " - Copia";

/** Menú de una tarea. Duplicar y eliminar se confirman en un Popover sobre el mismo botón. */
export default function TaskActions({
  task,
  onEdit,
  onStatusChange,
  onDuplicated,
  onDeleted,
}: {
  task: TaskResponse;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onDuplicated: (copy: TaskResponse) => void;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmation, setConfirmation] = useState<Confirmation>("duplicate");
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const isDelete = confirmation === "delete";

  function askConfirmation(next: Confirmation) {
    setConfirmation(next);
    setError(null);
    setConfirmOpen(true);
  }

  function finish(title: string) {
    setConfirmOpen(false);
    toast.add({ title, description: task.title, type: "success" });
  }

  async function handleConfirm() {
    if (pending) return;
    setPending(true);
    setError(null);
    try {
      if (isDelete) {
        const result = await deleteTask(task.id);
        if (!result.ok) {
          setError(result.error);
          return;
        }
        finish("Tarea eliminada");
        onDeleted();
      } else {
        const result = await saveTask(null, {
          title: task.title.slice(0, TASK_TITLE_MAX_LENGTH - COPY_SUFFIX.length) + COPY_SUFFIX,
          description: task.description,
          priority: task.priority,
          dueDate: task.dueDate,
          projectId: task.projectId,
          listId: task.listId,
          assigneeIds: task.assignees.map((assignee) => assignee.userId),
        });
        if (!result.ok) {
          setError(result.error);
          return;
        }
        finish("Tarea duplicada");
        onDuplicated(result.data);
      }
    } catch {
      setError("No se pudo conectar con el servidor.");
    } finally {
      setPending(false);
    }
  }

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          render={
            <Button
              ref={triggerRef}
              variant="ghost"
              size="icon"
              className="size-8"
              aria-label={`Acciones de ${task.title}`}
            >
              <HugeiconsIcon icon={MoreVerticalIcon} strokeWidth={2} />
            </Button>
          }
        />
        <DropdownMenuContent align="end" className="w-auto min-w-40">
          <DropdownMenuItem onClick={() => onEdit(task)}>
            <HugeiconsIcon icon={Edit03Icon} />
            Editar
          </DropdownMenuItem>
          <DropdownMenuSub>
            <DropdownMenuSubTrigger>
              <HugeiconsIcon icon={ArrowDataTransferHorizontalIcon} />
              Cambiar estatus
            </DropdownMenuSubTrigger>
            <DropdownMenuSubContent className="max-w-64">
              <StatusMenu task={task} onStatusChange={onStatusChange} />
            </DropdownMenuSubContent>
          </DropdownMenuSub>
          <DropdownMenuItem onClick={() => askConfirmation("duplicate")}>
            <HugeiconsIcon icon={Copy02Icon} />
            Duplicar
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem variant="destructive" onClick={() => askConfirmation("delete")}>
            <HugeiconsIcon icon={Delete02Icon} />
            Eliminar
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>

      <Popover
        open={confirmOpen}
        onOpenChange={(open) => {
          if (!pending) setConfirmOpen(open);
        }}
      >
        <PopoverContent anchor={triggerRef} finalFocus={triggerRef} align="end">
          <PopoverHeader>
            <PopoverTitle>{isDelete ? "¿Eliminar tarea?" : "¿Duplicar tarea?"}</PopoverTitle>
            <PopoverDescription className="wrap-anywhere">
              {isDelete
                ? `"${task.title}" se eliminará de manera permanente.`
                : `Se creará una copia de "${task.title}" como pendiente.`}
            </PopoverDescription>
          </PopoverHeader>
          {error && (
            <p role="alert" className="text-destructive">
              {error}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button variant="outline" disabled={pending} onClick={() => setConfirmOpen(false)}>
              Cancelar
            </Button>
            <Button
              variant={isDelete ? "destructive" : "default"}
              disabled={pending}
              onClick={() => void handleConfirm()}
            >
              {pending && <Spinner />}
              {isDelete ? "Eliminar" : "Duplicar"}
            </Button>
          </div>
        </PopoverContent>
      </Popover>
    </>
  );
}

/** Se monta al abrir el submenú, y entonces pide los estatus del proyecto. */
function StatusMenu({
  task,
  onStatusChange,
}: {
  task: TaskResponse;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
}) {
  const { options, error } = useStatusOptions(task.projectId);

  if (error) {
    return (
      <p role="alert" className="px-2 py-1.5 text-xs text-destructive">
        No se pudieron cargar los estatus. {error}
      </p>
    );
  }
  if (!options) {
    return (
      <p
        role="status"
        className="flex items-center gap-2 px-2 py-1.5 text-xs text-muted-foreground"
      >
        <Spinner />
        Cargando estatus...
      </p>
    );
  }

  return (
    <DropdownMenuRadioGroup
      value={getTaskStatus(task).value}
      onValueChange={(value: string) => {
        const status = options.find((option) => option.value === value);
        if (status) onStatusChange(task, status);
      }}
    >
      {options.map((option) => (
        <DropdownMenuRadioItem key={option.value} value={option.value} closeOnClick>
          <StatusLabel {...option} />
        </DropdownMenuRadioItem>
      ))}
    </DropdownMenuRadioGroup>
  );
}
