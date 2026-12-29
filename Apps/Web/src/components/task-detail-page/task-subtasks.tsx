"use client";

import { useState } from "react";
import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, Calendar05Icon } from "@hugeicons/core-free-icons";
import { changeTaskStatus } from "@/actions/tasks-actions";
import ChecklistProgress from "@/components/checklist-progress";
import LocalDateTime from "@/components/local-datetime";
import TaskActions from "@/components/my-tasks-page/task-actions";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { TaskStatusBadge } from "@/components/status-label";
import TaskAssignees from "@/components/task-assignees";
import TaskBlockedBadge from "@/components/task-blocked-badge";
import TaskDueBadge from "@/components/task-due-badge";
import TaskIdentifier from "@/components/task-identifier";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import { hasStatus, type StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import ProgressBar from "./progress-bar";

/** Subtareas de una tarea, con su avance. En solo lectura no aparece si no hay ninguna. */
export default function TaskSubtasks({
  task,
  subtasks,
  onChanged,
}: {
  task: TaskResponse;
  subtasks: TaskResponse[];
  onChanged: () => void;
}) {
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<TaskResponse | null>(null);

  function openForm(subtask: TaskResponse | null) {
    setEditing(subtask);
    setFormOpen(true);
  }

  async function handleStatusChange(subtask: TaskResponse, status: StatusOption) {
    if (hasStatus(subtask, status)) return;

    const result = await changeTaskStatus(subtask.id, status.value).catch(() => null);
    if (result?.ok) {
      onChanged();
    } else {
      toast.add({
        title: "No se pudo cambiar el estatus",
        description: result?.error ?? "No se pudo conectar con el servidor.",
        type: "error",
        priority: "high",
      });
    }
  }

  if (task.readOnly && subtasks.length === 0) return null;

  return (
    <section aria-labelledby="task-subtasks-title" className="flex min-w-0 flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="task-subtasks-title" className="font-semibold">
          Subtareas
        </h2>
        {!task.readOnly && (
          <Button variant="outline" onClick={() => openForm(null)}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Agregar subtarea
          </Button>
        )}
      </div>
      {subtasks.length > 0 ? (
        <>
          <ProgressBar
            label="Avance de las subtareas"
            completed={task.completedSubtaskCount}
            total={task.subtaskCount}
          />
          <ul className="divide-y rounded-lg border">
            {subtasks.map((subtask) => (
              <li key={subtask.id} className="flex items-center gap-2 px-3 py-2">
                <div className="flex min-w-0 flex-1 flex-wrap items-center justify-between gap-x-3 gap-y-1">
                  <Link
                    href={`/tasks/${subtask.id}`}
                    className="min-w-0 text-sm wrap-anywhere hover:underline"
                  >
                    {subtask.title}
                  </Link>
                  <div className="flex min-w-0 flex-wrap items-center gap-2 text-xs text-muted-foreground">
                    {subtask.dueDate && (
                      <span className="flex items-center gap-1">
                        <HugeiconsIcon icon={Calendar05Icon} size={14} />
                        <LocalDateTime value={subtask.dueDate} />
                      </span>
                    )}
                    <ChecklistProgress task={subtask} />
                    <TaskIdentifier task={subtask} />
                    <TaskDueBadge task={subtask} />
                    <TaskBlockedBadge task={subtask} />
                    <TaskStatusBadge task={subtask} />
                    <TaskAssignees assignees={subtask.assignees} />
                  </div>
                </div>
                {!subtask.readOnly && (
                  <TaskActions
                    task={subtask}
                    onEdit={openForm}
                    onStatusChange={(changed, status) => void handleStatusChange(changed, status)}
                    onDuplicated={onChanged}
                    onConverted={onChanged}
                    onDeleted={onChanged}
                  />
                )}
              </li>
            ))}
          </ul>
        </>
      ) : (
        <p className="text-sm text-muted-foreground">Sin subtareas</p>
      )}
      <TaskFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        task={editing}
        parent={task}
        onSaved={onChanged}
      />
    </section>
  );
}
