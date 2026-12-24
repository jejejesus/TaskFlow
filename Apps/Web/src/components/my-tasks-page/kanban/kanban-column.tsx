"use client";

import { useDroppable } from "@dnd-kit/core";
import { Badge } from "@/components/ui/badge";
import type { TaskCurrentStatus } from "@/lib/api/tasks";
import { statusLabels } from "@/lib/util/constants";
import { cn } from "@/lib/util/utils";

export default function KanbanColumn({
  status,
  count,
  children,
}: {
  status: TaskCurrentStatus;
  count: number;
  children: React.ReactNode;
}) {
  const { setNodeRef, isOver } = useDroppable({ id: status });

  return (
    <section
      ref={setNodeRef}
      aria-label={statusLabels[status]}
      className={cn(
        "flex min-h-40 min-w-0 flex-col gap-3 rounded-lg border bg-muted/40 p-3 transition-colors",
        isOver && "border-primary bg-primary/5",
      )}
    >
      <header className="flex items-center justify-between gap-2">
        <h2 className="text-sm font-medium">{statusLabels[status]}</h2>
        <Badge variant="secondary" aria-label={`${count} tareas`}>
          {count}
        </Badge>
      </header>
      {count === 0 ? (
        <p className="rounded-lg border border-dashed px-3 py-6 text-center text-muted-foreground">
          No hay tareas en esta columna.
        </p>
      ) : (
        children
      )}
    </section>
  );
}
