"use client";

import { useEffect, useState } from "react";

export function LocalDateTime({
  value,
  dateStyle = "medium",
  timeStyle = "short",
}: {
  value: string | null;
  dateStyle?: "short" | "medium" | "long" | "full";
  timeStyle?: "short" | "medium";
}) {
  const [label, setLabel] = useState<string | null>(null);

  useEffect(() => {
    if (!value) {
      setLabel(null);
      return;
    }
    const date = new Date(value);
    setLabel(
      Number.isNaN(date.getTime())
        ? "Fecha inválida"
        : new Intl.DateTimeFormat("es-MX", { dateStyle, timeStyle }).format(date),
    );
  }, [value, dateStyle, timeStyle]);

  if (!value) return null;
  const title = Number.isNaN(new Date(value).getTime()) ? undefined : new Date(value).toISOString();
  return (
    <time dateTime={value} title={title}>
      {label ?? "…"}
    </time>
  );
}
