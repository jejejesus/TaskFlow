"use client";

import { HugeiconsIcon } from "@hugeicons/react";
import { Alert02Icon, Clock01Icon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";
import { useToday } from "@/hooks/use-today";
import type { TaskResponse } from "@/lib/api/tasks";
import { dueStatusStyles } from "@/lib/util/constants";
import { getDueStatus } from "@/lib/util/due-date";

/** Avisa si la tarea está vencida o por vencer; no muestra nada en los demás casos. */
export default function TaskDueBadge({ task }: { task: Pick<TaskResponse, "dueDate" | "status"> }) {
  const today = useToday();
  const dueStatus = today === null ? null : getDueStatus(task, today);
  if (!dueStatus) return null;

  return (
    <Badge className={dueStatusStyles[dueStatus.type]}>
      <HugeiconsIcon
        icon={dueStatus.type === "overdue" ? Alert02Icon : Clock01Icon}
        strokeWidth={2}
      />
      {dueStatus.label}
    </Badge>
  );
}
