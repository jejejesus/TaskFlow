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
import { taskBoardStatuses, type TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";
import { KanbanCard, KanbanCardOverlay } from "./kanban-card";
import KanbanColumn from "./kanban-column";
import {
  detectColumn,
  findColumnStatus,
  getAnnouncements,
  moveBetweenColumns,
  screenReaderInstructions,
} from "./kanban-dnd";

export default function KanbanBoard({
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

  function handleDragEnd({ active, over }: DragEndEvent) {
    setDraggedId(null);
    const task = tasks.find((item) => item.id === active.id);
    const status = findColumnStatus(over?.id);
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
      accessibility={{ announcements: getAnnouncements(tasks), screenReaderInstructions }}
    >
      <div className="grid flex-1 grid-cols-1 gap-4 pt-2 md:grid-cols-3">
        {taskBoardStatuses.map((status) => {
          const columnTasks = tasks.filter((task) => task.status === status);

          return (
            <KanbanColumn key={status} status={status} count={columnTasks.length}>
              {columnTasks.map((task) => (
                <KanbanCard
                  key={task.id}
                  task={task}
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
        {dragged && <KanbanCardOverlay task={dragged} />}
      </DragOverlay>
    </DndContext>
  );
}
