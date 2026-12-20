import { useState } from "react";
import { Button } from "@/components/ui/button";
import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon } from "@hugeicons/core-free-icons";
import {
  GetTasksQuery,
  TaskAllowedSortFields,
  TaskCurrentStatus,
  TaskPriority,
} from "@/lib/api/tasks";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "../ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { ApiError } from "@/lib/api/tasks";
import { Suspense } from "react";
import TableTasks from "./tasks-table";
import { QueryTasks } from "./tasks-query";
import { serverTasks } from "@/lib/api/server";

function ListData() {
  try {
    const tasks = serverTasks.list(query);

    return tasks?.items.length === 0 ? (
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
      <TableTasks tasks={tasks.items} />
    );
  } catch (error) {
    return (
      <Alert variant="destructive" className="max-w-md" role="alert">
        <AlertTitle>Error al cargar datos</AlertTitle>
        <AlertDescription>
          {error instanceof ApiError ? error.message : "No se pudo conectar con el servidor."}
        </AlertDescription>
      </Alert>
    );
  }
}

export default function TasksList() {
  const [filterReset, setFilterReset] = useState(0);
  const [queryParams, setQueryParams] = useState<GetTasksQuery>({
    Page: 1,
    PageSize: 10,
    Status: TaskCurrentStatus.Done,
    Priority: TaskPriority.Low,
    Search: "",
    SortBy: TaskAllowedSortFields.CreatedAt,
    SortDirection: "asc",
  });

  function updateQuery() {}

  return (
    <section className="flex h-full min-h-0 flex-col">
      <div className="shrink-0">
        <QueryTasks key={filterReset} queryParams={queryParams} onQueryChange={updateQuery} />
      </div>

      <Suspense
        fallback={
          <Empty className="flex-1 min-h-0">
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando tareas...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <ListData />
      </Suspense>
    </section>
  );
}
