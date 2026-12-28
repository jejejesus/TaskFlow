"use client";

import { toast } from "@/components/ui/toast";
import type { TaskResponse } from "@/lib/api/tasks";
import { cn } from "@/lib/util/utils";

/** Identificador de la tarea, que se copia con un clic. Las tareas sin proyecto no tienen. */
export default function TaskIdentifier({
  task,
  className,
}: {
  task: Pick<TaskResponse, "identifier">;
  className?: string;
}) {
  const { identifier } = task;
  if (!identifier) return null;

  async function handleCopy(text: string) {
    try {
      await navigator.clipboard.writeText(text);
      toast.add({ title: "Identificador copiado", description: text, type: "success" });
    } catch {
      // El navegador solo permite copiar con HTTPS o en localhost, y la persona puede negarlo.
      toast.add({ title: "No se pudo copiar el identificador", description: text, type: "error" });
    }
  }

  return (
    <button
      type="button"
      data-no-drag
      title="Copiar identificador"
      aria-label={`Copiar ${identifier}`}
      onClick={() => void handleCopy(identifier)}
      className={cn(
        "w-fit shrink-0 cursor-pointer rounded-sm text-xs font-normal whitespace-nowrap text-muted-foreground outline-none hover:text-foreground hover:underline focus-visible:ring-2 focus-visible:ring-ring/50",
        className,
      )}
    >
      {identifier}
    </button>
  );
}
