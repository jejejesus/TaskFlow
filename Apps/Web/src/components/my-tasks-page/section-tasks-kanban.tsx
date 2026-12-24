"use client";

import { useEffect, useOptimistic, useState, useTransition, type SyntheticEvent } from "react";
import {
  closestCenter,
  DndContext,
  DragOverlay,
  KeyboardCode,
  KeyboardSensor,
  MouseSensor,
  pointerWithin,
  TouchSensor,
  useDraggable,
  useDroppable,
  useSensor,
  useSensors,
  type Announcements,
  type CollisionDetection,
  type DragEndEvent,
  type KeyboardCoordinateGetter,
} from "@dnd-kit/core";
import { HugeiconsIcon } from "@hugeicons/react";
import { Calendar05Icon, DragDropVerticalIcon } from "@hugeicons/core-free-icons";
import { changeTaskStatus, listAllMyTasks } from "@/actions/tasks-actions";
import LocalDateTime from "@/components/local-datetime";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import { cn } from "@/lib/util/utils";
import { taskBoardStatuses, type TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";
import { priorityLabels, priorityStyles, statusLabels } from "@/lib/util/constants";
import TaskActions from "./task-actions";
import { TasksEmpty, TasksError, TasksLoading } from "./tasks-states";

type StatusChange = { id: string; status: TaskCurrentStatus };

export default function TasksKanban({
  active,
  reloadKey,
  onCreate,
  onEdit,
  onChanged,
}: {
  active: boolean;
  reloadKey: number;
  onCreate: () => void;
  onEdit: (task: TaskResponse) => void;
  onChanged: () => void;
}) {
  const [tasks, setTasks] = useState<TaskResponse[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();
  // La tarjeta cambia de columna al soltarla y regresa sola si la API rechaza el cambio.
  const [shownTasks, moveTask] = useOptimistic(tasks, (current, change: StatusChange) =>
    current ? replaceTask(current, change) : current,
  );

  useEffect(() => {
    if (!active) return;
    let ignore = false;

    startTransition(async () => {
      const result = await listAllMyTasks().catch(() => null);
      if (ignore) return;

      startTransition(() => {
        if (result?.ok) {
          setTasks(result.data);
          setError(null);
        } else {
          setError(result?.error ?? "No se pudo conectar con el servidor.");
        }
      });
    });

    return () => {
      ignore = true;
    };
  }, [active, reloadKey]);

  function handleStatusChange(task: TaskResponse, status: TaskCurrentStatus) {
    if (task.status === status) return;

    startTransition(async () => {
      moveTask({ id: task.id, status });
      const result = await changeTaskStatus(task.id, status).catch(() => null);

      if (result?.ok) {
        startTransition(() => {
          setTasks((current) => current && replaceTask(current, result.data));
        });
      } else {
        toast.add({
          title: "No se pudo cambiar el estatus",
          description: result?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  return (
    <section aria-label="Tablero de tareas" aria-busy={isPending} className="flex h-full flex-col">
      {error ? (
        <TasksError message={error} onRetry={onChanged} />
      ) : shownTasks === null ? (
        <TasksLoading />
      ) : shownTasks.length === 0 ? (
        <TasksEmpty onCreate={onCreate} onReload={onChanged} />
      ) : (
        <Board
          tasks={shownTasks}
          onEdit={onEdit}
          onStatusChange={handleStatusChange}
          onChanged={onChanged}
        />
      )}
    </section>
  );
}

function replaceTask(tasks: TaskResponse[], changes: Partial<TaskResponse> & { id: string }) {
  return tasks.map((task) => (task.id === changes.id ? { ...task, ...changes } : task));
}

// El puntero manda; con teclado no hay puntero y se usa la columna más cercana.
const detectColumn: CollisionDetection = (args) =>
  args.pointerCoordinates ? pointerWithin(args) : closestCenter(args);

/** Con teclado, cada flecha salta a la columna anterior o siguiente. */
const moveBetweenColumns: KeyboardCoordinateGetter = (event, { context }) => {
  const step =
    event.code === KeyboardCode.Right || event.code === KeyboardCode.Down
      ? 1
      : event.code === KeyboardCode.Left || event.code === KeyboardCode.Up
        ? -1
        : 0;
  if (!step) return;
  event.preventDefault();

  const { over, collisionRect, droppableRects } = context;
  if (!over || !collisionRect) return;
  const next = taskBoardStatuses[taskBoardStatuses.indexOf(Number(over.id)) + step];
  const column = next && droppableRects.get(next);
  if (!column) return;

  return {
    x: column.left + (column.width - collisionRect.width) / 2,
    y: column.top + (column.height - collisionRect.height) / 2,
  };
};

function Board({
  tasks,
  onEdit,
  onStatusChange,
  onChanged,
}: {
  tasks: TaskResponse[];
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: TaskCurrentStatus) => void;
  onChanged: () => void;
}) {
  const [draggedId, setDraggedId] = useState<string | null>(null);
  const dragged = tasks.find((task) => task.id === draggedId);
  const sensors = useSensors(
    useSensor(MouseSensor, { activationConstraint: { distance: 6 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 200, tolerance: 8 } }),
    useSensor(KeyboardSensor, { coordinateGetter: moveBetweenColumns }),
  );

  const titleOf = (id: string | number) => tasks.find((task) => task.id === id)?.title ?? "";
  const announcements: Announcements = {
    onDragStart: ({ active }) => `Tomaste la tarea ${titleOf(active.id)}.`,
    onDragOver: ({ over }) => (over ? `Sobre la columna ${statusLabels[Number(over.id)]}.` : ""),
    onDragEnd: ({ active, over }) =>
      over
        ? `Soltaste la tarea ${titleOf(active.id)} en ${statusLabels[Number(over.id)]}.`
        : `La tarea ${titleOf(active.id)} no se movió.`,
    onDragCancel: ({ active }) => `Se canceló el movimiento de ${titleOf(active.id)}.`,
  };

  function handleDragEnd({ active, over }: DragEndEvent) {
    setDraggedId(null);
    const task = tasks.find((item) => item.id === active.id);
    if (task && over) onStatusChange(task, Number(over.id));
  }

  return (
    <DndContext
      id="my-tasks-kanban"
      sensors={sensors}
      collisionDetection={detectColumn}
      onDragStart={({ active }) => setDraggedId(String(active.id))}
      onDragEnd={handleDragEnd}
      onDragCancel={() => setDraggedId(null)}
      accessibility={{
        announcements,
        screenReaderInstructions: {
          draggable:
            "Presiona espacio para tomar la tarea, usa las flechas para cambiarla de columna, espacio para soltarla o escape para cancelar.",
        },
      }}
    >
      <div className="grid flex-1 grid-cols-1 gap-4 pt-2 md:grid-cols-3">
        {taskBoardStatuses.map((status) => (
          <Column key={status} status={status} count={countByStatus(tasks, status)}>
            {tasks
              .filter((task) => task.status === status)
              .map((task) => (
                <DraggableCard
                  key={task.id}
                  task={task}
                  onEdit={onEdit}
                  onStatusChange={onStatusChange}
                  onChanged={onChanged}
                />
              ))}
          </Column>
        ))}
      </div>
      <DragOverlay dropAnimation={null}>
        {dragged && (
          <article className={cn(cardStyles, "cursor-grabbing shadow-lg")}>
            <CardBody task={dragged} handle={<DragHandle />} />
          </article>
        )}
      </DragOverlay>
    </DndContext>
  );
}

function countByStatus(tasks: TaskResponse[], status: TaskCurrentStatus) {
  return tasks.filter((task) => task.status === status).length;
}

function Column({
  status,
  count,
  children,
}: {
  status: TaskCurrentStatus;
  count: number;
  children: React.ReactNode;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: status });

  return (
    <section
      ref={setNodeRef}
      aria-label={statusLabels[status]}
      className={cn(
        "flex min-h-40 min-w-0 flex-col gap-3 rounded-lg border bg-muted/40 p-3 transition-colors",
        isOver && "border-primary bg-primary/5",
      )}
    >
      <header className="flex items-center justify-between gap-2">
        <h2 className="text-sm font-medium">{statusLabels[status]}</h2>
        <Badge variant="secondary" aria-label={`${count} tareas`}>
          {count}
        </Badge>
      </header>
      {count === 0 ? (
        <p className="rounded-lg border border-dashed px-3 py-6 text-center text-muted-foreground">
          No hay tareas en esta columna.
        </p>
      ) : (
        children
      )}
    </section>
  );
}

const cardStyles =
  "flex flex-col gap-2 rounded-lg bg-card p-3 text-xs/relaxed text-card-foreground ring-1 ring-foreground/10";

function DraggableCard({
  task,
  onEdit,
  onStatusChange,
  onChanged,
}: {
  task: TaskResponse;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: TaskCurrentStatus) => void;
  onChanged: () => void;
}) {
  const { attributes, listeners, setNodeRef, setActivatorNodeRef, isDragging } = useDraggable({
    id: task.id,
  });

  // El menú y el Popover viven en portales, pero sus eventos de React llegan hasta la tarjeta.
  const startDrag = (name: string) => (event: SyntheticEvent<HTMLElement>) => {
    const target = event.target as HTMLElement;
    if (!event.currentTarget.contains(target) || target.closest("[data-no-drag]")) return;
    listeners?.[name]?.(event);
  };

  return (
    <article
      ref={setNodeRef}
      aria-label={task.title}
      onMouseDown={startDrag("onMouseDown")}
      onTouchStart={startDrag("onTouchStart")}
      onKeyDown={startDrag("onKeyDown")}
      className={cn(cardStyles, "cursor-grab touch-manipulation", isDragging && "opacity-40")}
    >
      <CardBody
        task={task}
        handle={
          <DragHandle
            ref={setActivatorNodeRef}
            {...attributes}
            aria-label={`Mover ${task.title}`}
          />
        }
        actions={
          <div data-no-drag className="-my-1 -mr-1">
            <TaskActions
              task={task}
              onEdit={onEdit}
              onStatusChange={onStatusChange}
              onChanged={onChanged}
            />
          </div>
        }
      />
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
  handle,
  actions,
}: {
  task: TaskResponse;
  handle: React.ReactNode;
  actions?: React.ReactNode;
}) {
  return (
    <>
      <div className="flex items-start gap-1">
        {handle}
        <h3 className="min-w-0 flex-1 pt-0.5 text-sm font-medium wrap-anywhere">{task.title}</h3>
        {actions}
        {task.projectName && (
          <Badge variant="outline" className="max-w-full">
            <span
              className="size-2 shrink-0 rounded-full bg-muted-foreground"
              style={task.projectColor ? { backgroundColor: task.projectColor } : undefined}
            />
            <span className="truncate">{task.projectName}</span>
          </Badge>
        )}
      </div>
      {task.description && (
        <p className="line-clamp-3 wrap-anywhere text-muted-foreground">{task.description}</p>
      )}
      <div className="flex flex-wrap items-center gap-2">
        <Badge className={priorityStyles[task.priority] ?? "bg-muted text-muted-foreground"}>
          {priorityLabels[task.priority] ?? "Desconocido"}
        </Badge>
        {task.dueDate && (
          <p className="flex items-center gap-1 text-muted-foreground">
            <HugeiconsIcon icon={Calendar05Icon} size={14} />
            <LocalDateTime value={task.dueDate} />
          </p>
        )}
      </div>
    </>
  );
}
