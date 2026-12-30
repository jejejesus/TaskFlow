"use client";

import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowTurnBackwardIcon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import type { TrashedTaskResponse } from "@/lib/api/trash";
import { restoreTaskFromTrash } from "@/lib/util/restore-task";

export default function RestoreButton({
  task,
  onRestored,
}: {
  task: TrashedTaskResponse;
  onRestored: () => void;
}) {
  const [pending, setPending] = useState(false);

  async function handleClick() {
    setPending(true);
    const restored = await restoreTaskFromTrash(task);
    setPending(false);
    if (restored) onRestored();
  }

  return (
    <Button
      variant="outline"
      disabled={pending || task.parentIsInTrash}
      aria-label={`Restaurar ${task.title}`}
      title={task.parentIsInTrash ? "Restaura antes su tarea principal" : undefined}
      onClick={() => void handleClick()}
    >
      {pending ? (
        <Spinner />
      ) : (
        <HugeiconsIcon icon={ArrowTurnBackwardIcon} strokeWidth={2} data-icon="inline-start" />
      )}
      Restaurar
    </Button>
  );
}
