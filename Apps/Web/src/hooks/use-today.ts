import { useSyncExternalStore } from "react";
import { getLocalDay } from "@/lib/util/due-date";

function subscribe(onChange: () => void) {
  let timer: ReturnType<typeof setTimeout>;

  function scheduleMidnight() {
    const now = new Date();
    const midnight = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1);
    timer = setTimeout(() => {
      onChange();
      scheduleMidnight();
    }, midnight.getTime() - now.getTime());
  }

  // Los temporizadores se detienen si el equipo se suspende, así que también se revisa al volver.
  document.addEventListener("visibilitychange", onChange);
  scheduleMidnight();

  return () => {
    document.removeEventListener("visibilitychange", onChange);
    clearTimeout(timer);
  };
}

/** Día actual en la zona horaria del navegador; es null en el servidor, que no la conoce. */
export function useToday(): number | null {
  return useSyncExternalStore(
    subscribe,
    () => getLocalDay(new Date()),
    () => null,
  );
}
