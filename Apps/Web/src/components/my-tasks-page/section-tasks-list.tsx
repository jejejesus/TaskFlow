import { Suspense } from "react";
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
import { serverTasks } from "@/lib/api/server";
import { ApiError, parseTaskQuery, type TaskSearchParams } from "@/lib/api/tasks";
import TasksFilters from "./tasks-filters";
import TableTasks from "./tasks-table";

async function ListData({ searchParams }: { searchParams: Promise<TaskSearchParams> }) {
  const query = parseTaskQuery(await searchParams);

  try {
    const tasks = await serverTasks.list(query);

    return tasks.items.length === 0 ? (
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

export default function TasksList({ searchParams }: { searchParams: Promise<TaskSearchParams> }) {
  return (
    <section className="flex h-full min-h-0 flex-col">
      <div className="shrink-0">
        <TasksFilters />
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
        <ListData searchParams={searchParams} />
      </Suspense>
    </section>
  );
}
