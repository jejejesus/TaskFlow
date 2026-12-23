"use client";

import { useEffect, useState, useTransition } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon } from "@hugeicons/core-free-icons";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { listMyTasks } from "@/actions/tasks-actions";
import { TaskAllowedSortFields, type GetTasksQuery, type TaskResponse } from "@/lib/api/tasks";
import { QueryTasks } from "./tasks-query";
import TableTasks from "./tasks-table";

const INITIAL_QUERY: GetTasksQuery = {
  Page: 1,
  PageSize: 10,
  SortBy: TaskAllowedSortFields.CreatedAt,
  SortDirection: "asc",
};

export default function TasksList() {
  const [query, setQuery] = useState<GetTasksQuery>(INITIAL_QUERY);
  const [tasks, setTasks] = useState<TaskResponse[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();

  useEffect(() => {
    let ignore = false;

    startTransition(async () => {
      const result = await listMyTasks(query);

      if (ignore) return;

      if (result.ok) {
        setTasks(result.data.items);
        setError(null);
      } else {
        setTasks(null);
        setError(result.error);
      }
    });

    return () => {
      ignore = true;
    };
  }, [query]);

  function handleQueryChange(updates: Partial<GetTasksQuery>) {
    setQuery((current) => ({ ...current, ...updates }));
  }

  return (
    <section className="flex h-full min-h-0 flex-col" aria-busy={isPending}>
      <div className="shrink-0">
        <QueryTasks queryParams={query} onQueryChange={handleQueryChange} />
      </div>

      {error ? (
        <Alert variant="destructive" className="max-w-md" role="alert">
          <AlertTitle>Error al cargar datos</AlertTitle>
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      ) : tasks === null ? (
        <Empty className="flex-1 min-h-0">
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <Spinner />
            </EmptyMedia>
            <EmptyTitle>Cargando tareas...</EmptyTitle>
          </EmptyHeader>
        </Empty>
      ) : tasks.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={TaskRemove02Icon} />
            </EmptyMedia>
            <EmptyTitle>Sin tareas</EmptyTitle>
            <EmptyDescription>
              Todavía no tienes ningúna tarea, inicia creando una nueva.
            </EmptyDescription>
          </EmptyHeader>
          <EmptyContent className="flex-row justify-center gap-2">
            <Button>Crear tarea</Button>
            <Button variant="ghost">Recargar</Button>
          </EmptyContent>
        </Empty>
      ) : (
        <TableTasks tasks={tasks} />
      )}
    </section>
  );
}
