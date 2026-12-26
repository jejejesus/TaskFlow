"use client";

import { useEffect, useState, useTransition } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon, ArrowRight01Icon } from "@hugeicons/core-free-icons";
import { changeTaskStatus, listMyTasks } from "@/actions/tasks-actions";
import { Button } from "@/components/ui/button";
import { Pagination, PaginationContent, PaginationItem } from "@/components/ui/pagination";
import { toast } from "@/components/ui/toast";
import {
  TaskAllowedSortFields,
  type GetTasksQuery,
  type PagedResponse,
  type TaskCurrentStatus,
  type TaskResponse,
} from "@/lib/api/tasks";
import { statusLabels } from "@/lib/util/constants";
import { QueryTasks } from "./tasks-query";
import { TasksEmpty, TasksError, TasksLoading, TasksNoResults } from "./tasks-states";
import TableTasks from "./tasks-table";

const INITIAL_QUERY: GetTasksQuery = {
  Page: 1,
  PageSize: 10,
  SortBy: TaskAllowedSortFields.CreatedAt,
  SortDirection: "asc",
};

export default function TasksList({
  projectId,
  active,
  reloadKey,
  onCreate,
  onEdit,
  onChanged,
}: {
  projectId?: string;
  active: boolean;
  reloadKey: number;
  onCreate: () => void;
  onEdit: (task: TaskResponse) => void;
  onChanged: () => void;
}) {
  const [query, setQuery] = useState<GetTasksQuery>(INITIAL_QUERY);
  const [result, setResult] = useState<PagedResponse<TaskResponse> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();

  const hasFilters =
    Boolean(query.Search) || query.Status !== undefined || query.Priority !== undefined;

  useEffect(() => {
    if (!active) return;
    let ignore = false;

    startTransition(async () => {
      const response = await listMyTasks(query, projectId).catch(() => null);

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
  }, [active, projectId, query, reloadKey]);

  function handleQueryChange(updates: Partial<GetTasksQuery>) {
    setQuery((current) => ({ ...current, ...updates }));
  }

  async function handleStatusChange(task: TaskResponse, status: TaskCurrentStatus) {
    if (task.status === status) return;

    const response = await changeTaskStatus(task.id, status).catch(() => null);
    if (response?.ok) {
      toast.add({
        title: "Estatus actualizado",
        description: `${task.title}: ${statusLabels[status]}`,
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
        <QueryTasks queryParams={query} onQueryChange={handleQueryChange} />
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
                Status: undefined,
                Priority: undefined,
                Page: 1,
              })
            }
          />
        ) : (
          <TasksEmpty onCreate={onCreate} onReload={onChanged} />
        )
      ) : (
        <>
          <TableTasks
            tasks={result.items}
            onEdit={onEdit}
            onStatusChange={(task, status) => void handleStatusChange(task, status)}
            onChanged={onChanged}
          />
          <TasksPagination
            result={result}
            disabled={isPending}
            onPageChange={(Page) => handleQueryChange({ Page })}
          />
        </>
      )}
    </section>
  );
}

function TasksPagination({
  result,
  disabled,
  onPageChange,
}: {
  result: PagedResponse<TaskResponse>;
  disabled: boolean;
  onPageChange: (page: number) => void;
}) {
  const { page, totalPages, totalCount } = result;

  return (
    <div className="flex flex-wrap items-center gap-x-6 gap-y-2 text-muted-foreground">
      <p>{totalCount === 1 ? "1 tarea" : `${totalCount} tareas`}</p>
      {totalPages > 1 && (
        <Pagination aria-label="Paginación" className="mx-0 w-auto">
          <PaginationContent className="gap-2">
            <PaginationItem>
              <Button
                variant="outline"
                disabled={disabled || page <= 1}
                onClick={() => onPageChange(page - 1)}
              >
                <HugeiconsIcon icon={ArrowLeft01Icon} strokeWidth={2} data-icon="inline-start" />
                Anterior
              </Button>
            </PaginationItem>
            <PaginationItem aria-live="polite">
              Página {page} de {totalPages}
            </PaginationItem>
            <PaginationItem>
              <Button
                variant="outline"
                disabled={disabled || page >= totalPages}
                onClick={() => onPageChange(page + 1)}
              >
                Siguiente
                <HugeiconsIcon icon={ArrowRight01Icon} strokeWidth={2} data-icon="inline-end" />
              </Button>
            </PaginationItem>
          </PaginationContent>
        </Pagination>
      )}
    </div>
  );
}
