import type { ComponentProps } from "react";
import ConfirmPopover from "@/components/confirm-popover";
import type { TaskCurrentStatus, TaskResponse } from "@/lib/api/tasks";
import { getStatusWarning } from "@/lib/util/status-warning";

/** Avisa de lo que queda abierto antes de empezar o terminar la tarea, y deja continuar. */
export default function StatusWarningPopover({
  task,
  group,
  onConfirmed,
  ...popover
}: {
  task: TaskResponse;
  /** Grupo del estatus elegido; undefined si todavía no se elige ninguno. */
  group: TaskCurrentStatus | undefined;
} & Pick<
  ComponentProps<typeof ConfirmPopover>,
  "open" | "onOpenChange" | "anchor" | "side" | "align" | "onConfirmed"
>) {
  // El motivo puede desaparecer mientras está abierto, por ejemplo si terminan la otra tarea.
  const warning = (group && getStatusWarning(task, group)) ?? {
    title: "¿Cambiar el estatus?",
    description: "La tarea ya no tiene nada pendiente.",
    confirmLabel: "Cambiar estatus",
  };

  return (
    <ConfirmPopover
      {...popover}
      {...warning}
      variant="default"
      onConfirm={async () => ({ ok: true, data: null })}
      onConfirmed={onConfirmed}
    />
  );
}
