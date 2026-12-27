import { useEffect, useEffectEvent, useRef, useState, useSyncExternalStore } from "react";
import {
  getRealtimeEventsSince,
  getRealtimePosition,
  getReloadDelay,
  initialPageRefresh,
  pageRefresh,
  subscribeToRealtime,
  type RealtimeEvent,
} from "@/lib/realtime";

/**
 * Llama a `onEvent` con cada aviso. Next.js conserva oculta la página anterior al navegar; si se
 * vuelve a ella, también recibe los avisos que llegaron mientras tanto.
 */
export function useRealtimeEvents(onEvent: (event: RealtimeEvent) => void) {
  const position = useRef<number | null>(null);
  const handleEvent = useEffectEvent(onEvent);

  useEffect(() => {
    if (position.current !== null) {
      for (const event of getRealtimeEventsSince(position.current)) handleEvent(event);
    }
    position.current = getRealtimePosition();

    return subscribeToRealtime((event) => {
      position.current = getRealtimePosition();
      handleEvent(event);
    });
  }, []);
}

/** Vuelve a pedir datos propios de un componente cuando llega un aviso que le toca. */
export function useRealtimeReload(matches: (event: RealtimeEvent) => boolean, reload: () => void) {
  const [wanted, setWanted] = useState(false);
  const lastReload = useRef(0);
  const handleReload = useEffectEvent(reload);

  useRealtimeEvents((event) => {
    if (matches(event)) setWanted(true);
  });

  useEffect(() => {
    if (!wanted) return;

    const timer = setTimeout(() => {
      lastReload.current = Date.now();
      setWanted(false);
      handleReload();
    }, getReloadDelay(lastReload.current));

    return () => clearTimeout(timer);
  }, [wanted]);
}

/**
 * Actualiza la página cuando llega un aviso que le toca. Devuelve true si hay cambios en espera
 * porque la persona está escribiendo.
 */
export function useRealtimeRefresh(matches: (event: RealtimeEvent) => boolean) {
  const { requested, holds, round } = useSyncExternalStore(
    pageRefresh.subscribe,
    pageRefresh.get,
    () => initialPageRefresh,
  );
  const [changedRound, setChangedRound] = useState<number | null>(null);

  useRealtimeEvents((event) => {
    if (!matches(event)) return;
    pageRefresh.request();
    // Al reconectarse no se sabe si algo cambió, y un seguidor nuevo no amerita un aviso.
    if (event.type !== "resync" && event.type !== "followers") {
      setChangedRound(pageRefresh.get().round);
    }
  });

  return requested && holds > 0 && changedRound === round;
}

/** Mientras `active` sea true, los cambios de otras personas no actualizan la página. */
export function useRefreshHold(active: boolean) {
  useEffect(() => {
    if (active) return pageRefresh.hold();
  }, [active]);
}
