"use client";

import type { SyntheticEvent } from "react";
import Link from "next/link";
import { useDraggable } from "@dnd-kit/core";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  Calendar05Icon,
  DragDropVerticalIcon,
  LeftToRightListBulletIcon,
} from "@hugeicons/core-free-icons";
import ChecklistProgress from "@/components/checklist-progress";
import LocalDateTime from "@/components/local-datetime";
import ReadOnlyBadge from "@/components/read-only-badge";
import { TaskStatusBadge } from "@/components/status-label";
import SubtaskProgress from "@/components/subtask-progress";
import TaskAssignees from "@/components/task-assignees";
import TaskBlockedBadge from "@/components/task-blocked-badge";
import TaskDueBadge from "@/components/task-due-badge";
import TaskIdentifier from "@/components/task-identifier";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import type { StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import { priorityLabels, priorityStyles } from "@/lib/util/constants";
import { cn } from "@/lib/util/utils";
import TaskActions from "../task-actions";

const cardStyles =
  "flex flex-col gap-2 rounded-lg bg-card p-3 text-xs/relaxed text-card-foreground ring-1 ring-foreground/10";

export function getCardId(taskId: string) {
  return `kanban-task-${taskId}`;
}

export function KanbanCard({
  task,
  showStatus,
  onEdit,
  onStatusChange,
  onChanged,
}: {
  task: TaskResponse;
  showStatus: boolean;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onChanged: () => void;
}) {
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, isDragging } = useDraggable({
    id: task.id,
    disabled: task.readOnly,
  });

  // El menú y el Popover viven en portales, pero sus eventos de React llegan hasta la tarjeta.
  const startDrag = (name: string) => (event: SyntheticEvent<HTMLElement>) => {
    const { target } = event;
    if (!(target instanceof Element)) return;
    if (!event.currentTarget.contains(target) || target.closest("[data-no-drag]")) return;
    listeners?.[name]?.(event);
  };

  return (
    <article
      ref={setNodeRef}
      id={getCardId(task.id)}
      aria-label={task.title}
      onMouseDown={startDrag("onMouseDown")}
      onTouchStart={startDrag("onTouchStart")}
      onKeyDown={startDrag("onKeyDown")}
      className={cn(
        cardStyles,
        !task.readOnly && "cursor-grab touch-manipulation",
        isDragging && "opacity-40",
      )}
    >
      <CardBody
        task={task}
        showStatus={showStatus}
        handle={
          !task.readOnly && (
            <DragHandle
              ref={setActivatorNodeRef}
              {...attributes}
              aria-label={`Mover ${task.title}`}
            />
          )
        }
        actions={
          !task.readOnly && (
            <div data-no-drag className="-my-1 -mr-1">
              <TaskActions
                task={task}
                onEdit={onEdit}
                onStatusChange={onStatusChange}
                onDuplicated={onChanged}
                onConverted={onChanged}
                onDeleted={onChanged}
              />
            </div>
          )
        }
      />
    </article>
  );
}

/** Copia de la tarjeta que sigue al puntero mientras se arrastra. */
export function KanbanCardOverlay({
  task,
  showStatus,
}: {
  task: TaskResponse;
  showStatus: boolean;
}) {
  return (
    <article className={cn(cardStyles, "cursor-grabbing shadow-lg")}>
      <CardBody task={task} showStatus={showStatus} handle={<DragHandle />} />
    </article>
  );
}

function DragHandle(props: React.ComponentProps<typeof Button>) {
  return (
    <Button variant="ghost" size="icon-sm" className="-ml-1 cursor-grab" {...props}>
      <HugeiconsIcon icon={DragDropVerticalIcon} strokeWidth={2} />
    </Button>
  );
}

function CardBody({
  task,
  showStatus,
  handle,
  actions,
}: {
  task: TaskResponse;
  /** Hace falta cuando la columna es un grupo, que reúne varios estatus. */
  showStatus: boolean;
  handle: React.ReactNode;
  actions?: React.ReactNode;
}) {
  return (
    <>
      <div className="flex items-center gap-1 max-md:flex-wrap">
        {handle}

        <h3
          className="line-clamp-2 min-w-0 flex-1 text-sm font-medium wrap-anywhere max-md:basis-[calc(100%-5rem)]"
          title={task.title}
        >
          <Link href={`/tasks/${task.id}`} draggable={false} className="hover:underline">
            {task.title}
          </Link>
        </h3>
        <TaskIdentifier task={task} />
        {task.projectName && (
          <Badge
            variant="outline"
            className="max-w-2/5 shrink max-md:order-last max-md:max-w-full"
            title={task.projectName}
          >
            <span
              className="size-2 shrink-0 rounded-full bg-muted-foreground"
              style={task.projectColor ? { backgroundColor: task.projectColor } : undefined}
            />
            <span className="truncate">{task.projectName}</span>
          </Badge>
        )}
        {actions}
      </div>
      {task.parentTaskId && (
        <p className="truncate text-muted-foreground" title={task.parentTaskTitle ?? undefined}>
          Subtarea de {task.parentTaskTitle}
        </p>
      )}
      {task.description && (
        <p className="line-clamp-3 wrap-anywhere text-muted-foreground">{task.description}</p>
      )}
      <div className="flex flex-wrap items-center gap-2">
        {showStatus && <TaskStatusBadge task={task} />}
        <Badge className={priorityStyles[task.priority] ?? "bg-muted text-muted-foreground"}>
          {priorityLabels[task.priority] ?? "Desconocido"}
        </Badge>
        <SubtaskProgress task={task} />
        <ChecklistProgress task={task} />
        {task.listName && (
          <p
            className="flex max-w-full min-w-0 items-center gap-1 text-muted-foreground"
            title={task.listName}
          >
            <HugeiconsIcon icon={LeftToRightListBulletIcon} size={14} className="shrink-0" />
            <span className="sr-only">Lista:</span>
            <span className="truncate">{task.listName}</span>
          </p>
        )}
        {task.dueDate && (
          <p className="flex items-center gap-1 text-muted-foreground">
            <HugeiconsIcon icon={Calendar05Icon} size={14} />
            <LocalDateTime value={task.dueDate} />
          </p>
        )}
        <TaskDueBadge task={task} />
        <TaskBlockedBadge task={task} />
        {task.readOnly && <ReadOnlyBadge projectStatus={task.projectStatus} />}
        <div className="ml-auto">
          <TaskAssignees assignees={task.assignees} />
        </div>
      </div>
    </>
  );
}
