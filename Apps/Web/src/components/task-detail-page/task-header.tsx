import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon, Edit03Icon } from "@hugeicons/core-free-icons";
import TaskActions from "@/components/my-tasks-page/task-actions";
import ReadOnlyBadge from "@/components/read-only-badge";
import TaskIdentifier from "@/components/task-identifier";
import { Button } from "@/components/ui/button";
import type { StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import CopyLinkButton from "./copy-link-button";

/** Página que contiene la tarea: su tarea principal, su proyecto o Mis tareas. */
export function getParentPath(task: TaskResponse) {
  if (task.parentTaskId) return `/tasks/${task.parentTaskId}`;
  return task.projectId ? `/projects/${task.projectId}` : "/my-tasks";
}

export default function TaskHeader({
  task,
  onEdit,
  onStatusChange,
  onDuplicated,
  onConverted,
  onDeleted,
}: {
  task: TaskResponse;
  onEdit: () => void;
  onStatusChange: (status: StatusOption) => void;
  onDuplicated: (copy: TaskResponse) => void;
  onConverted: () => void;
  onDeleted: () => void;
}) {
  return (
    <header className="flex flex-col gap-2">
      <Link
        href={getParentPath(task)}
        className="flex w-fit max-w-full items-center gap-1 text-sm text-muted-foreground hover:text-foreground hover:underline"
      >
        <HugeiconsIcon icon={ArrowLeft01Icon} size={16} strokeWidth={2} className="shrink-0" />
        <span className="truncate">{task.parentTaskTitle ?? task.projectName ?? "Mis tareas"}</span>
      </Link>
      <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
        <div className="flex gap-2 ">
          <h1 className="min-w-0 flex-1 text-2xl font-semibold tracking-tight wrap-anywhere max-md:basis-full">
            {task.title}
          </h1>
          <TaskIdentifier task={task} className="text-sm" />
        </div>

        <div className="flex items-center gap-2">
          {task.readOnly && <ReadOnlyBadge projectStatus={task.projectStatus} />}
          <CopyLinkButton path={`/tasks/${task.id}`} />
          {!task.readOnly && (
            <>
              <Button onClick={onEdit}>
                <HugeiconsIcon icon={Edit03Icon} strokeWidth={2} data-icon="inline-start" />
                Editar
              </Button>
              <TaskActions
                task={task}
                onEdit={onEdit}
                onStatusChange={(_, status) => onStatusChange(status)}
                onDuplicated={onDuplicated}
                onConverted={onConverted}
                onDeleted={onDeleted}
              />
            </>
          )}
        </div>
      </div>
    </header>
  );
}
