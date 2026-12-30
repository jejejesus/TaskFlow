"use client";

import Link from "next/link";
import { useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon } from "@hugeicons/core-free-icons";
import LocalDateTime from "@/components/local-datetime";
import ReadOnlyBadge from "@/components/read-only-badge";
import RestoreButton from "@/components/trash-page/restore-button";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import { isInactive } from "@/lib/api/projects";
import type { TrashedTaskResponse } from "@/lib/api/trash";
import { affectsTask } from "@/lib/realtime";
import { cn } from "@/lib/util/utils";

/** Reemplaza el detalle de una tarea eliminada, por ejemplo al abrirla desde una notificación. */
export default function TaskInTrash({ task }: { task: TrashedTaskResponse }) {
  const router = useRouter();
  const [, startTransition] = useTransition();
  useRealtimeRefresh((event) => affectsTask(event, task));

  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={Delete02Icon} />
        </EmptyMedia>
        <EmptyTitle>Tarea en la papelera</EmptyTitle>
        <EmptyDescription className="wrap-anywhere">
          {task.deletedByName} eliminó &quot;{task.title}&quot; el{" "}
          <LocalDateTime value={task.deletedAt} />.
          {task.parentIsInTrash &&
            ` Para restaurarla, restaura antes su tarea principal, "${task.parentTaskTitle}".`}
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent className="flex-row flex-wrap justify-center gap-2">
        {task.projectStatus !== null && isInactive(task.projectStatus) ? (
          <ReadOnlyBadge projectStatus={task.projectStatus} />
        ) : (
          <RestoreButton task={task} onRestored={() => startTransition(() => router.refresh())} />
        )}
        <Link href="/trash" className={cn(buttonVariants({ variant: "outline" }))}>
          Ver papelera
        </Link>
      </EmptyContent>
    </Empty>
  );
}
