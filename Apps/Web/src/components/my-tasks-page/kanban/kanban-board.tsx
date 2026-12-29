"use client";

import { useRef, useState } from "react";
import {
  DndContext,
  DragOverlay,
  KeyboardSensor,
  MouseSensor,
  TouchSensor,
  useSensor,
  useSensors,
  type DragEndEvent,
} from "@dnd-kit/core";
import { hasStatus, type StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import { getStatusWarning } from "@/lib/util/status-warning";
import StatusWarningPopover from "../status-warning-popover";
import { getCardId, KanbanCard, KanbanCardOverlay } from "./kanban-card";
import KanbanColumn from "./kanban-column";
import {
  detectColumn,
  getAnnouncements,
  moveBetweenColumns,
  screenReaderInstructions,
} from "./kanban-dnd";

export default function KanbanBoard({
  tasks,
  columns,
  showStatus,
  onEdit,
  onStatusChange,
  onDraggingChange,
  onChanged,
}: {
  tasks: TaskResponse[];
  /** Estatus del proyecto, o los tres grupos si hay tareas de varios. */
  columns: StatusOption[];
  showStatus: boolean;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onDraggingChange: (dragging: boolean) => void;
  onChanged: () => void;
}) {
  const [draggedId, setDraggedId] = useState<string | null>(null);
  // Mientras se confirma, la tarjeta se queda en su columna.
  const [warned, setWarned] = useState<{ task: TaskResponse; status: StatusOption } | null>(null);
  const [warningOpen, setWarningOpen] = useState(false);
  const warningAnchor = useRef<HTMLElement | null>(null);
  const dragged = tasks.find((task) => task.id === draggedId);
  const sensors = useSensors(
    useSensor(MouseSensor, { activationConstraint: { distance: 6 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 200, tolerance: 8 } }),
    useSensor(KeyboardSensor, { coordinateGetter: moveBetweenColumns }),
  );

  function handleDragEnd(event: DragEndEvent) {
    setDraggedId(null);
    drop(event);
    // Después de guardar el cambio, para que no se actualice entre uno y otro.
    onDraggingChange(false);
  }

  function drop({ active, over }: DragEndEvent) {
    const task = tasks.find((item) => item.id === active.id);
    const status = columns.find((column) => column.value === over?.id);
    if (!task || !status) return;

    if (getStatusWarning(task, status.group)) {
      warningAnchor.current = document.getElementById(getCardId(task.id));
      setWarned({ task, status });
      setWarningOpen(true);
    } else {
      onStatusChange(task, status);
    }
  }

  return (
    <DndContext
      id="my-tasks-kanban"
      sensors={sensors}
      collisionDetection={detectColumn}
      onDragStart={({ active }) => {
        setDraggedId(String(active.id));
        onDraggingChange(true);
      }}
      onDragEnd={handleDragEnd}
      onDragCancel={() => {
        setDraggedId(null);
        onDraggingChange(false);
      }}
      accessibility={{ announcements: getAnnouncements(tasks, columns), screenReaderInstructions }}
    >
      <div className="grid flex-1 grid-cols-1 gap-4 pt-2 md:auto-cols-[minmax(16rem,1fr)] md:grid-flow-col md:grid-cols-none">
        {columns.map((status) => {
          const columnTasks = tasks.filter((task) => findColumn(task, columns) === status);

          return (
            <KanbanColumn key={status.value} status={status} count={columnTasks.length}>
              {columnTasks.map((task) => (
                <KanbanCard
                  key={task.id}
                  task={task}
                  showStatus={showStatus}
                  onEdit={onEdit}
                  onStatusChange={onStatusChange}
                  onChanged={onChanged}
                />
              ))}
            </KanbanColumn>
          );
        })}
      </div>
      <DragOverlay dropAnimation={null}>
        {dragged && <KanbanCardOverlay task={dragged} showStatus={showStatus} />}
      </DragOverlay>
      {warned && (
        <StatusWarningPopover
          task={warned.task}
          group={warned.status.group}
          open={warningOpen}
          onOpenChange={setWarningOpen}
          anchor={warningAnchor}
          align="center"
          onConfirmed={() => onStatusChange(warned.task, warned.status)}
        />
      )}
    </DndContext>
  );
}

/** Si el estatus se acaba de eliminar, la tarea se muestra en su grupo hasta recargar. */
function findColumn(task: TaskResponse, columns: StatusOption[]) {
  return (
    columns.find((column) => hasStatus(task, column)) ??
    columns.find((column) => column.group === task.status) ??
    columns[0]
  );
}
