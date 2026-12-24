import {
  closestCenter,
  KeyboardCode,
  pointerWithin,
  type Announcements,
  type CollisionDetection,
  type KeyboardCoordinateGetter,
  type ScreenReaderInstructions,
  type UniqueIdentifier,
} from "@dnd-kit/core";
import { taskBoardStatuses, type TaskResponse } from "@/lib/api/tasks";
import { statusLabels } from "@/lib/util/constants";

/** El id de cada columna es su estatus. */
export function findColumnStatus(id: UniqueIdentifier | undefined) {
  return taskBoardStatuses.find((status) => status === id);
}

// El puntero manda; con teclado no hay puntero y se usa la columna más cercana.
export const detectColumn: CollisionDetection = (args) =>
  args.pointerCoordinates ? pointerWithin(args) : closestCenter(args);

/** Con teclado, cada flecha salta a la columna anterior o siguiente. */
export const moveBetweenColumns: KeyboardCoordinateGetter = (event, { context }) => {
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
  const next =
    taskBoardStatuses[taskBoardStatuses.findIndex((status) => status === over.id) + step];
  const column = next && droppableRects.get(next);
  if (!column) return;

  return {
    x: column.left + (column.width - collisionRect.width) / 2,
    y: column.top + (column.height - collisionRect.height) / 2,
  };
};

export const screenReaderInstructions: ScreenReaderInstructions = {
  draggable:
    "Presiona espacio para tomar la tarea, usa las flechas para cambiarla de columna, espacio para soltarla o escape para cancelar.",
};

export function getAnnouncements(tasks: TaskResponse[]): Announcements {
  const titleOf = (id: UniqueIdentifier) => tasks.find((task) => task.id === id)?.title ?? "";
  const columnOf = (id: UniqueIdentifier) => statusLabels[Number(id)];

  return {
    onDragStart: ({ active }) => `Tomaste la tarea ${titleOf(active.id)}.`,
    onDragOver: ({ over }) => (over ? `Sobre la columna ${columnOf(over.id)}.` : ""),
    onDragEnd: ({ active, over }) =>
      over
        ? `Soltaste la tarea ${titleOf(active.id)} en ${columnOf(over.id)}.`
        : `La tarea ${titleOf(active.id)} no se movió.`,
    onDragCancel: ({ active }) => `Se canceló el movimiento de ${titleOf(active.id)}.`,
  };
}
