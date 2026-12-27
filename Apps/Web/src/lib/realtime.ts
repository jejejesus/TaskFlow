/**
 * Avisos en tiempo real que recibió esta pestaña. Los publica `RealtimeConnection` y los escuchan
 * los hooks de `use-realtime.ts`.
 */

export type RealtimeEvent = {
  type:
    | "task"
    | "comments"
    | "attachments"
    | "followers"
    | "project"
    | "notifications"
    | "access"
    /** Lo publica la web al reconectarse: pudo perderse cualquier cambio. */
    | "resync";
  taskId?: string | null;
  parentTaskId?: string | null;
  projectId?: string | null;
};

/** Suficientes para una página que se ocultó un momento; si se perdieron más, se actualiza. */
const MAX_RECENT = 100;

const listeners = new Set<(event: RealtimeEvent) => void>();
const recent: RealtimeEvent[] = [];
let position = 0;

export function publishRealtimeEvent(event: RealtimeEvent) {
  position += 1;
  recent.push(event);
  if (recent.length > MAX_RECENT) recent.shift();
  for (const listener of listeners) listener(event);
}

export function subscribeToRealtime(listener: (event: RealtimeEvent) => void) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

/** Cuántos avisos han llegado. Sirve para pedir después los que falten. */
export function getRealtimePosition() {
  return position;
}

export function getRealtimeEventsSince(since: number): RealtimeEvent[] {
  const missed = position - since;
  if (missed <= 0) return [];
  return missed > recent.length ? [{ type: "resync" }] : recent.slice(-missed);
}

/** Puede cambiar lo que se ve de cualquier tarea o proyecto. */
export function affectsEverything({ type, taskId, projectId }: RealtimeEvent) {
  return type === "resync" || type === "access" || (type === "task" && !taskId && !projectId);
}

/** Cambió una tarea, un estatus o una lista; con `projectId`, solo los de ese proyecto. */
export function affectsTasks(event: RealtimeEvent, projectId?: string) {
  if (affectsEverything(event)) return true;
  if (event.type !== "task" && event.type !== "project") return false;
  return projectId === undefined || event.projectId === projectId;
}

/** Cambiaron los datos de la tarea, su tarea principal, sus subtareas o su proyecto. */
export function affectsTask(
  event: RealtimeEvent,
  task: { id: string; parentTaskId: string | null; projectId: string | null },
) {
  if (affectsEverything(event)) return true;
  if (event.type === "project") return event.projectId === task.projectId;
  if (event.type === "followers") return event.taskId === task.id;
  return (
    event.type === "task" &&
    (event.taskId === task.id ||
      event.parentTaskId === task.id ||
      event.taskId === task.parentTaskId)
  );
}

/**
 * Actualización de la página completa, con `router.refresh()`. Todos la piden aquí para que varios
 * avisos terminen en una sola, y espera mientras alguien escribe: si la página ya no está
 * disponible, actualizarla borraría el texto.
 */
type PageRefresh = { requested: boolean; forced: boolean; holds: number; round: number };

let refresh: PageRefresh = { requested: false, forced: false, holds: 0, round: 0 };
const refreshListeners = new Set<() => void>();

function setRefresh(changes: Partial<PageRefresh>) {
  refresh = { ...refresh, ...changes };
  for (const listener of refreshListeners) listener();
}

export const pageRefresh = {
  get: () => refresh,
  subscribe(listener: () => void) {
    refreshListeners.add(listener);
    return () => {
      refreshListeners.delete(listener);
    };
  },
  request() {
    if (!refresh.requested) setRefresh({ requested: true });
  },
  /** La hace aunque alguien esté escribiendo. */
  force() {
    setRefresh({ requested: true, forced: true });
  },
  /** Se llama justo antes de actualizar. */
  start() {
    setRefresh({ requested: false, forced: false, round: refresh.round + 1 });
  },
  hold() {
    setRefresh({ holds: refresh.holds + 1 });
    return () => setRefresh({ holds: refresh.holds - 1 });
  },
};

export const initialPageRefresh: PageRefresh = refresh;

/** Agrupa los avisos seguidos y deja al menos dos segundos entre una actualización y otra. */
export function getReloadDelay(lastReload: number) {
  return Math.max(300, lastReload + 2000 - Date.now());
}
