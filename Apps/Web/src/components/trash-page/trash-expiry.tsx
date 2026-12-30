"use client";

import { useToday } from "@/hooks/use-today";
import { getLocalDay } from "@/lib/util/due-date";

/** Cuánto falta para que la tarea se borre sola. */
export default function TrashExpiry({ expiresAt }: { expiresAt: string }) {
  const today = useToday();
  if (today === null) return "…";

  const daysLeft = getLocalDay(new Date(expiresAt)) - today;
  const label = daysLeft <= 0 ? "Hoy" : daysLeft === 1 ? "Mañana" : `En ${daysLeft} días`;
  return <span className={daysLeft <= 3 ? "text-destructive" : undefined}>{label}</span>;
}
