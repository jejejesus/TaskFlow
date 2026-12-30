"use client";

import { useRef, useState, type ComponentProps } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  ArrowDataTransferHorizontalIcon,
  Copy02Icon,
  CornerDownRightIcon,
  CornerUpLeftIcon,
  Delete02Icon,
  Edit03Icon,
  MoreVerticalIcon,
} from "@hugeicons/core-free-icons";
import { deleteTask, saveTask, setTaskParent } from "@/actions/tasks-actions";
import ConfirmPopover from "@/components/confirm-popover";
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
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { useStatusOptions } from "@/hooks/use-status-options";
import { getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import { TASK_TITLE_MAX_LENGTH, type ParentTask, type TaskResponse } from "@/lib/api/tasks";
import { TRASH_RETENTION_DAYS } from "@/lib/api/trash";
import { notifyTaskDeleted } from "@/lib/util/restore-task";
import { getStatusWarning } from "@/lib/util/status-warning";
import ParentTaskField from "./parent-task-field";
import StatusWarningPopover from "./status-warning-popover";

type Confirmation = "duplicate" | "delete" | "demote" | "promote";

type ConfirmationContent = Omit<
  ComponentProps<typeof ConfirmPopover>,
  "open" | "onOpenChange" | "anchor"
>;

const COPY_SUFFIX = " - Copia";

/** Menú de una tarea. Las acciones se confirman en un Popover sobre el mismo botón. */
export default function TaskActions({
  task,
  onEdit,
  onStatusChange,
  onDuplicated,
  onConverted,
  onDeleted,
}: {
  task: TaskResponse;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onDuplicated: (copy: TaskResponse) => void;
  /** La tarea pasó a ser subtarea, o dejó de serlo. */
  onConverted: () => void;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmation, setConfirmation] = useState<Confirmation>("duplicate");
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [parent, setParent] = useState<ParentTask | null>(null);
  const [warnedStatus, setWarnedStatus] = useState<StatusOption | null>(null);
  const [warningOpen, setWarningOpen] = useState(false);
  const copy = useRef<TaskResponse | null>(null);

  function askConfirmation(next: Confirmation) {
    setConfirmation(next);
    setParent(null);
    setConfirmOpen(true);
  }

  function handleStatusSelect(status: StatusOption) {
    if (getStatusWarning(task, status.group)) {
      setWarnedStatus(status);
      setWarningOpen(true);
    } else {
      onStatusChange(task, status);
    }
  }

  function notify(title: string) {
    toast.add({ title, description: task.title, type: "success" });
  }

  async function duplicate() {
    const result = await saveTask(null, {
      title: task.title.slice(0, TASK_TITLE_MAX_LENGTH - COPY_SUFFIX.length) + COPY_SUFFIX,
      description: task.description,
      priority: task.priority,
      dueDate: task.dueDate,
      projectId: task.parentTaskId ? null : task.projectId,
      listId: task.parentTaskId ? null : task.listId,
      parentTaskId: task.parentTaskId,
      assigneeIds: task.assignees.map((assignee) => assignee.userId),
      customFields: task.customFields.map(({ fieldId, value }) => ({ fieldId, value })),
    });
    copy.current = result.ok ? result.data : null;
    return result;
  }

  const confirmations: Record<Confirmation, ConfirmationContent> = {
    duplicate: {
      title: "¿Duplicar tarea?",
      description:
        `Se creará una copia de "${task.title}" como pendiente.` + describeNotCopied(task),
      confirmLabel: "Duplicar",
      variant: "default",
      onConfirm: duplicate,
      onConfirmed: () => {
        notify("Tarea duplicada");
        if (copy.current) onDuplicated(copy.current);
      },
    },
    demote: {
      title: "¿Convertir en subtarea?",
      description: `"${task.title}" será parte de la tarea que elijas.`,
      children: <ParentTaskField task={task} value={parent} onValueChange={setParent} />,
      confirmLabel: "Convertir",
      confirmDisabled: parent === null,
      variant: "default",
      onConfirm: () => setTaskParent(task.id, parent?.id ?? null),
      onConfirmed: () => {
        notify("Ahora es una subtarea");
        onConverted();
      },
    },
    promote: {
      title: "¿Convertir en tarea?",
      description: `"${task.title}" dejará de ser subtarea de "${task.parentTaskTitle}".`,
      confirmLabel: "Convertir",
      variant: "default",
      onConfirm: () => setTaskParent(task.id, null),
      onConfirmed: () => {
        notify("Ahora es una tarea");
        onConverted();
      },
    },
    delete: {
      title: task.subtaskCount > 0 ? "¿Eliminar tarea y subtareas?" : "¿Eliminar tarea?",
      description: describeDeletion(task),
      confirmLabel: "Eliminar",
      variant: "destructive",
      onConfirm: () => deleteTask(task.id),
      onConfirmed: () => {
        notifyTaskDeleted(task);
        onDeleted();
      },
    },
  };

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
              <StatusMenu task={task} onSelect={handleStatusSelect} />
            </DropdownMenuSubContent>
          </DropdownMenuSub>
          <DropdownMenuItem onClick={() => askConfirmation("duplicate")}>
            <HugeiconsIcon icon={Copy02Icon} />
            Duplicar
          </DropdownMenuItem>
          {task.parentTaskId ? (
            <DropdownMenuItem onClick={() => askConfirmation("promote")}>
              <HugeiconsIcon icon={CornerUpLeftIcon} />
              Convertir en tarea
            </DropdownMenuItem>
          ) : (
            // Solo hay un nivel: una tarea con subtareas no puede ser subtarea de otra.
            <DropdownMenuItem
              disabled={task.subtaskCount > 0}
              onClick={() => askConfirmation("demote")}
            >
              <HugeiconsIcon icon={CornerDownRightIcon} />
              Convertir en subtarea
            </DropdownMenuItem>
          )}
          <DropdownMenuSeparator />
          <DropdownMenuItem variant="destructive" onClick={() => askConfirmation("delete")}>
            <HugeiconsIcon icon={Delete02Icon} />
            Eliminar
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>

      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        {...confirmations[confirmation]}
      />
      <StatusWarningPopover
        task={task}
        group={warnedStatus?.group}
        open={warningOpen}
        onOpenChange={setWarningOpen}
        anchor={triggerRef}
        onConfirmed={() => {
          if (warnedStatus) onStatusChange(task, warnedStatus);
        }}
      />
    </>
  );
}

function describeNotCopied(task: TaskResponse) {
  const parts = [
    task.subtaskCount > 0 && "subtareas",
    task.checklistItemCount > 0 && "listas de verificación",
  ].filter(Boolean);
  return parts.length > 0 ? ` Sus ${parts.join(" y ")} no se copian.` : "";
}

function describeDeletion(task: TaskResponse) {
  if (task.subtaskCount === 0) {
    return `"${task.title}" se moverá a la papelera. Podrás restaurarla durante ${TRASH_RETENTION_DAYS} días.`;
  }

  const subtasks = task.subtaskCount === 1 ? "su subtarea" : `sus ${task.subtaskCount} subtareas`;
  return `"${task.title}" y ${subtasks} se moverán a la papelera. Podrás restaurarlas durante ${TRASH_RETENTION_DAYS} días.`;
}

/** Se monta al abrir el submenú, y entonces pide los estatus del proyecto. */
function StatusMenu({
  task,
  onSelect,
}: {
  task: TaskResponse;
  onSelect: (status: StatusOption) => void;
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
        if (status) onSelect(status);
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
