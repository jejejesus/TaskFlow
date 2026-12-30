"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon } from "@hugeicons/core-free-icons";
import { deleteTaskPermanently } from "@/actions/trash-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { TrashedTaskResponse } from "@/lib/api/trash";

export default function DeletePermanentlyButton({
  task,
  onDeleted,
}: {
  task: TrashedTaskResponse;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      <Button
        ref={triggerRef}
        variant="ghost"
        size="icon"
        aria-label={`Eliminar definitivamente ${task.title}`}
        title="Eliminar definitivamente"
        onClick={() => setConfirmOpen(true)}
      >
        <HugeiconsIcon icon={Delete02Icon} strokeWidth={2} />
      </Button>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        title="¿Eliminar definitivamente?"
        description={`${describeTask(task)} con sus comentarios y archivos. Esta acción no se puede deshacer.`}
        confirmLabel="Eliminar"
        onConfirm={() => deleteTaskPermanently(task.id)}
        onConfirmed={() => {
          toast.add({
            title: "Tarea eliminada definitivamente",
            description: task.title,
            type: "success",
          });
          onDeleted();
        }}
      />
    </>
  );
}

function describeTask({ title, subtaskCount }: TrashedTaskResponse) {
  if (subtaskCount === 0) return `"${title}" se eliminará`;

  const subtasks = subtaskCount === 1 ? "su subtarea" : `sus ${subtaskCount} subtareas`;
  return `"${title}" y ${subtasks} se eliminarán`;
}
