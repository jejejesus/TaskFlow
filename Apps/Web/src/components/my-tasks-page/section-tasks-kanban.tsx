"use client";

import { useEffect, useOptimistic, useRef, useState, useTransition } from "react";
import { listProjectStatuses } from "@/actions/statuses-actions";
import { changeTaskStatus, listAllMyTasks } from "@/actions/tasks-actions";
import { toast } from "@/components/ui/toast";
import {
  groupStatusOptions,
  hasStatus,
  toStatusOption,
  withStatus,
  type StatusOption,
} from "@/lib/api/statuses";
import type { ListFilterValue } from "@/lib/api/lists";
import type { TaskResponse } from "@/lib/api/tasks";
import KanbanBoard from "./kanban/kanban-board";
import { TasksEmpty, TasksError, TasksLoading } from "./tasks-states";

const CONNECTION_ERROR = "No se pudo conectar con el servidor.";

type StatusChange = { id: string; status: StatusOption };

export default function TasksKanban({
  projectId,
  list,
  onlyMine,
  canCreate,
  active,
  reloadKey,
  onShowAll,
  onCreate,
  onEdit,
  onChanged,
  onStatusSaved,
}: {
  projectId?: string;
  list: ListFilterValue;
  /** Solo las asignadas a la persona. */
  onlyMine: boolean;
  canCreate: boolean;
  active: boolean;
  reloadKey: number;
  onShowAll: () => void;
  onCreate: () => void;
  onEdit: (task: TaskResponse) => void;
  onChanged: () => void;
  onStatusSaved?: () => void;
}) {
  const [tasks, setTasks] = useState<TaskResponse[] | null>(null);
  const [columns, setColumns] = useState<StatusOption[]>(groupStatusOptions);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();
  // La tarjeta cambia de columna al soltarla y regresa sola si la API rechaza el cambio.
  const [shownTasks, moveTask] = useOptimistic(
    tasks,
    (current, change: StatusChange) =>
      current?.map((task) => (task.id === change.id ? withStatus(task, change.status) : task)) ??
      null,
  );

  // Arrastres y cambios de estatus en curso. Lo que se pidió antes de terminar uno ya no sirve:
  // regresaría la tarjeta a su columna anterior.
  const busy = useRef({ count: 0, version: 0, skipped: false });
  const [retryKey, setRetryKey] = useState(0);

  function beginChange() {
    busy.current.count += 1;
    busy.current.version += 1;
  }

  function endChange() {
    busy.current.count -= 1;
    if (busy.current.count === 0 && busy.current.skipped) setRetryKey((current) => current + 1);
  }

  useEffect(() => {
    if (!active) return;
    let ignore = false;
    const { version } = busy.current;
    busy.current.skipped = false;

    startTransition(async () => {
      const [result, statuses] = await Promise.all([
        listAllMyTasks(projectId, list, onlyMine).catch(() => null),
        projectId ? listProjectStatuses(projectId).catch(() => null) : null,
      ]);
      if (ignore) return;

      if (busy.current.count > 0) {
        busy.current.skipped = true;
        return;
      }
      if (busy.current.version !== version) {
        setRetryKey((current) => current + 1);
        return;
      }

      startTransition(() => {
        if (!result?.ok) {
          setError(result?.error ?? CONNECTION_ERROR);
        } else if (projectId && !statuses?.ok) {
          setError(statuses?.error ?? CONNECTION_ERROR);
        } else {
          setTasks(result.data);
          setColumns(statuses?.ok ? statuses.data.map(toStatusOption) : groupStatusOptions);
          setError(null);
        }
      });
    });

    return () => {
      ignore = true;
    };
  }, [active, projectId, list, onlyMine, reloadKey, retryKey]);

  function handleStatusChange(task: TaskResponse, status: StatusOption) {
    if (hasStatus(task, status)) return;

    beginChange();
    startTransition(async () => {
      moveTask({ id: task.id, status });
      const result = await changeTaskStatus(task.id, status.value).catch(() => null);

      if (result?.ok) {
        startTransition(() => {
          setTasks((current) => current && replaceTask(current, result.data));
        });
        onStatusSaved?.();
      } else {
        toast.add({
          title: "No se pudo cambiar el estatus",
          description: result?.error ?? CONNECTION_ERROR,
          type: "error",
          priority: "high",
        });
      }
      endChange();
    });
  }

  return (
    <section aria-label="Tablero de tareas" aria-busy={isPending} className="flex h-full flex-col">
      {error ? (
        <TasksError message={error} onRetry={onChanged} />
      ) : shownTasks === null ? (
        <TasksLoading />
      ) : shownTasks.length === 0 ? (
        <TasksEmpty
          inList={list !== undefined}
          onShowAll={onlyMine ? onShowAll : undefined}
          onCreate={canCreate ? onCreate : undefined}
          onReload={onChanged}
        />
      ) : (
        <KanbanBoard
          tasks={shownTasks}
          columns={columns}
          showStatus={projectId === undefined}
          onEdit={onEdit}
          onStatusChange={handleStatusChange}
          onDraggingChange={(dragging) => (dragging ? beginChange() : endChange())}
          onChanged={onChanged}
        />
      )}
    </section>
  );
}

function replaceTask(tasks: TaskResponse[], changes: Partial<TaskResponse> & { id: string }) {
  return tasks.map((task) => (task.id === changes.id ? { ...task, ...changes } : task));
}
