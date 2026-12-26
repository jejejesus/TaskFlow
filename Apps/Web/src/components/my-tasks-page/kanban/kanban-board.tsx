"use client";

import { useState } from "react";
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
import { KanbanCard, KanbanCardOverlay } from "./kanban-card";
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
  onChanged,
}: {
  tasks: TaskResponse[];
  /** Estatus del proyecto, o los tres grupos si hay tareas de varios. */
  columns: StatusOption[];
  showStatus: boolean;
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onChanged: () => void;
}) {
  const [draggedId, setDraggedId] = useState<string | null>(null);
  const dragged = tasks.find((task) => task.id === draggedId);
  const sensors = useSensors(
    useSensor(MouseSensor, { activationConstraint: { distance: 6 } }),
    useSensor(TouchSensor, { activationConstraint: { delay: 200, tolerance: 8 } }),
    useSensor(KeyboardSensor, { coordinateGetter: moveBetweenColumns }),
  );

  function handleDragEnd({ active, over }: DragEndEvent) {
    setDraggedId(null);
    const task = tasks.find((item) => item.id === active.id);
    const status = columns.find((column) => column.value === over?.id);
    if (task && status) onStatusChange(task, status);
  }

  return (
    <DndContext
      id="my-tasks-kanban"
      sensors={sensors}
      collisionDetection={detectColumn}
      onDragStart={({ active }) => setDraggedId(String(active.id))}
      onDragEnd={handleDragEnd}
      onDragCancel={() => setDraggedId(null)}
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
