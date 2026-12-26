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
import type { StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";

// El puntero manda; con teclado no hay puntero y se usa la columna más cercana.
export const detectColumn: CollisionDetection = (args) =>
  args.pointerCoordinates ? pointerWithin(args) : closestCenter(args);

/**
 * Con teclado, cada flecha salta a la columna anterior o siguiente. dnd-kit guarda las columnas
 * en el orden en que se registran, así que se ordenan por su lugar en la pantalla.
 */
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
  const ids = [...droppableRects]
    .sort(([, a], [, b]) => a.left - b.left || a.top - b.top)
    .map(([id]) => id);
  const next = ids[ids.indexOf(over.id) + step];
  const column = next === undefined ? undefined : droppableRects.get(next);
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

export function getAnnouncements(tasks: TaskResponse[], columns: StatusOption[]): Announcements {
  const titleOf = (id: UniqueIdentifier) => tasks.find((task) => task.id === id)?.title ?? "";
  const columnOf = (id: UniqueIdentifier) =>
    columns.find((column) => column.value === id)?.name ?? "";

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
