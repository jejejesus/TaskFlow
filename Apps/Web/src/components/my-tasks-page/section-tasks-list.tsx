"use client";

import { useEffect, useState, useTransition } from "react";
import { changeTaskStatus, listMyTasks } from "@/actions/tasks-actions";
import PageNavigation from "@/components/page-navigation";
import { toast } from "@/components/ui/toast";
import type { ListFilterValue } from "@/lib/api/lists";
import { hasStatus, type StatusOption } from "@/lib/api/statuses";
import {
  TaskAllowedSortFields,
  type PagedResponse,
  type TaskListQuery,
  type TaskResponse,
} from "@/lib/api/tasks";
import { QueryTasks } from "./tasks-query";
import { TasksEmpty, TasksError, TasksLoading, TasksNoResults } from "./tasks-states";
import TableTasks from "./tasks-table";

const INITIAL_QUERY: TaskListQuery = {
  Page: 1,
  PageSize: 10,
  SortBy: TaskAllowedSortFields.CreatedAt,
  SortDirection: "asc",
};

export default function TasksList({
  projectId,
  list,
  showAssignee,
  canCreate,
  active,
  reloadKey,
  onCreate,
  onEdit,
  onChanged,
}: {
  projectId?: string;
  list: ListFilterValue;
  showAssignee: boolean;
  canCreate: boolean;
  active: boolean;
  reloadKey: number;
  onCreate: () => void;
  onEdit: (task: TaskResponse) => void;
  onChanged: () => void;
}) {
  const [query, setQuery] = useState<TaskListQuery>(INITIAL_QUERY);
  const [shownList, setShownList] = useState(list);
  const [result, setResult] = useState<PagedResponse<TaskResponse> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();

  if (list !== shownList) {
    setShownList(list);
    setQuery((current) => ({ ...current, Page: 1 }));
  }

  const hasFilters =
    Boolean(query.Search) ||
    query.ProjectId !== undefined ||
    query.Status !== undefined ||
    query.StatusId !== undefined ||
    query.Priority !== undefined ||
    query.Assignee !== undefined;

  useEffect(() => {
    if (!active) return;
    let ignore = false;

    startTransition(async () => {
      const response = await listMyTasks(
        { ...query, List: list },
        projectId ?? query.ProjectId,
      ).catch(() => null);

      if (ignore) return;

      if (!response?.ok) {
        setError(response?.error ?? "No se pudo conectar con el servidor.");
        return;
      }

      setError(null);
      const lastPage = Math.max(1, response.data.totalPages);
      if ((query.Page ?? 1) > lastPage) {
        // La página quedó vacía, por ejemplo al eliminar su última tarea.
        setQuery((current) => ({ ...current, Page: lastPage }));
      } else {
        setResult(response.data);
      }
    });

    return () => {
      ignore = true;
    };
  }, [active, projectId, list, query, reloadKey]);

  function handleQueryChange(updates: Partial<TaskListQuery>) {
    setQuery((current) => ({ ...current, ...updates }));
  }

  async function handleStatusChange(task: TaskResponse, status: StatusOption) {
    if (hasStatus(task, status)) return;

    const response = await changeTaskStatus(task.id, status.value).catch(() => null);
    if (response?.ok) {
      toast.add({
        title: "Estatus actualizado",
        description: `${task.title}: ${status.name}`,
        type: "success",
      });
      onChanged();
    } else {
      toast.add({
        title: "No se pudo cambiar el estatus",
        description: response?.error ?? "No se pudo conectar con el servidor.",
        type: "error",
        priority: "high",
      });
    }
  }

  return (
    <section className="flex h-full min-h-0 flex-col gap-2" aria-busy={isPending}>
      <div className="shrink-0">
        <QueryTasks
          queryParams={query}
          projectId={projectId}
          showAssignee={showAssignee}
          reloadKey={reloadKey}
          onQueryChange={handleQueryChange}
        />
      </div>

      {error ? (
        <TasksError message={error} onRetry={onChanged} />
      ) : result === null ? (
        <TasksLoading />
      ) : result.items.length === 0 ? (
        hasFilters ? (
          <TasksNoResults
            onClear={() =>
              handleQueryChange({
                Search: undefined,
                ProjectId: undefined,
                Status: undefined,
                StatusId: undefined,
                Priority: undefined,
                Assignee: undefined,
                Page: 1,
              })
            }
          />
        ) : (
          <TasksEmpty
            inList={list !== undefined}
            onCreate={canCreate ? onCreate : undefined}
            onReload={onChanged}
          />
        )
      ) : (
        <>
          <TableTasks
            tasks={result.items}
            onEdit={onEdit}
            onStatusChange={(task, status) => void handleStatusChange(task, status)}
            onChanged={onChanged}
          />
          <PageNavigation
            result={result}
            singular="tarea"
            plural="tareas"
            disabled={isPending}
            onPageChange={(Page) => handleQueryChange({ Page })}
          />
        </>
      )}
    </section>
  );
}
