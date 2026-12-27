"use client";

import { useRealtimeRefresh } from "@/hooks/use-realtime";
import { affectsTasks } from "@/lib/realtime";

/** Mantiene al día una página que muestra tareas pedidas desde el servidor. */
export default function RefreshOnTaskChanges() {
  useRealtimeRefresh((event) => affectsTasks(event));
  return null;
}
