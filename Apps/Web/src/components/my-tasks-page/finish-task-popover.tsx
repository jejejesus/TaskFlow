import type { ComponentProps } from "react";
import ConfirmPopover from "@/components/confirm-popover";
import type { TaskResponse } from "@/lib/api/tasks";

/** Avisa que la tarea tiene subtareas abiertas antes de terminarla. */
export default function FinishTaskPopover({
  task,
  onConfirmed,
  ...popover
}: {
  task: Pick<TaskResponse, "subtaskCount" | "completedSubtaskCount">;
} & Pick<
  ComponentProps<typeof ConfirmPopover>,
  "open" | "onOpenChange" | "anchor" | "side" | "align" | "onConfirmed"
>) {
  const open = task.subtaskCount - task.completedSubtaskCount;

  return (
    <ConfirmPopover
      {...popover}
      title="¿Terminar la tarea?"
      description={
        open === 1
          ? "Tiene 1 subtarea abierta, que conservará su estatus."
          : `Tiene ${open} subtareas abiertas, que conservarán su estatus.`
      }
      confirmLabel="Terminar tarea"
      variant="default"
      onConfirm={async () => ({ ok: true, data: null })}
      onConfirmed={onConfirmed}
    />
  );
}
