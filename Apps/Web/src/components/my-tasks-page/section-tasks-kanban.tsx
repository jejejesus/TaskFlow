"use client";

import { useEffect, useOptimistic, useState, useTransition } from "react";
import { changeTaskStatus, listAllMyTasks } from "@/actions/tasks-actions";
import { toast } from "@/components/ui/toast";
import type { TaskCurrentStatus, TaskResponse } from "@/lib/api/tasks";
import KanbanBoard from "./kanban/kanban-board";
import { TasksEmpty, TasksError, TasksLoading } from "./tasks-states";

type StatusChange = { id: string; status: TaskCurrentStatus };

export default function TasksKanban({
  projectId,
  canCreate,
  active,
  reloadKey,
  onCreate,
  onEdit,
  onChanged,
  onStatusSaved,
}: {
  projectId?: string;
  canCreate: boolean;
  active: boolean;
  reloadKey: number;
  onCreate: () => void;
  onEdit: (task: TaskResponse) => void;
  onChanged: () => void;
  onStatusSaved?: () => void;
}) {
  const [tasks, setTasks] = useState<TaskResponse[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();
  // La tarjeta cambia de columna al soltarla y regresa sola si la API rechaza el cambio.
  const [shownTasks, moveTask] = useOptimistic(tasks, (current, change: StatusChange) =>
    current ? replaceTask(current, change) : current,
  );

  useEffect(() => {
    if (!active) return;
    let ignore = false;

    startTransition(async () => {
      const result = await listAllMyTasks(projectId).catch(() => null);
      if (ignore) return;

      startTransition(() => {
        if (result?.ok) {
          setTasks(result.data);
          setError(null);
        } else {
          setError(result?.error ?? "No se pudo conectar con el servidor.");
        }
      });
    });

    return () => {
      ignore = true;
    };
  }, [active, projectId, reloadKey]);

  function handleStatusChange(task: TaskResponse, status: TaskCurrentStatus) {
    if (task.status === status) return;

    startTransition(async () => {
      moveTask({ id: task.id, status });
      const result = await changeTaskStatus(task.id, status).catch(() => null);

      if (result?.ok) {
        startTransition(() => {
          setTasks((current) => current && replaceTask(current, result.data));
        });
        onStatusSaved?.();
      } else {
        toast.add({
          title: "No se pudo cambiar el estatus",
          description: result?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  return (
    <section aria-label="Tablero de tareas" aria-busy={isPending} className="flex h-full flex-col">
      {error ? (
        <TasksError message={error} onRetry={onChanged} />
      ) : shownTasks === null ? (
        <TasksLoading />
      ) : shownTasks.length === 0 ? (
        <TasksEmpty onCreate={canCreate ? onCreate : undefined} onReload={onChanged} />
      ) : (
        <KanbanBoard
          tasks={shownTasks}
          onEdit={onEdit}
          onStatusChange={handleStatusChange}
          onChanged={onChanged}
        />
      )}
    </section>
  );
}

function replaceTask(tasks: TaskResponse[], changes: Partial<TaskResponse> & { id: string }) {
  return tasks.map((task) => (task.id === changes.id ? { ...task, ...changes } : task));
}
