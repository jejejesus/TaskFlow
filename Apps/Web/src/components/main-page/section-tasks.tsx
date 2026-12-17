import Link from "next/link";
import { Badge } from "@/components/ui/badge";
import { LocalDate } from "@/components/local-date";
import { TaskResponse } from "@/lib/api/tasks";
import { statusLabels, statusStyles } from "@/lib/util/constants";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "../ui/empty";
import { Button } from "../ui/button";
import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon } from "@hugeicons/core-free-icons";
import { Spinner } from "../ui/spinner";

export default function Tasks({
  tasks,
  loading = false,
}: {
  tasks: TaskResponse[];
  loading?: boolean;
}) {
  return (
    <section className="flex flex-1 flex-col p-3 xl:col-span-2">
      <div className="pb-3">
        <Link
          className="font-semibold hover:text-primary hover:underline"
          href="/my-tasks?view=list"
        >
          Tareas
        </Link>
      </div>
      {loading ? (
        <Empty>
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
        <ul className="divide-y">
          {tasks.map((task) => (
            <li
              key={task.id}
              className="flex flex-wrap items-center justify-between gap-3 py-1 first:pt-0 last:pb-0"
            >
              <div className="min-w-0">
                <p className="truncate">{task.title}</p>
                <p className="text-sm text-muted-foreground">
                  Vencimiento: <LocalDate value={task.dueDate} />
                </p>
              </div>
              <Badge className={statusStyles[task.status] ?? "bg-muted text-muted-foreground"}>
                {statusLabels[task.status] ?? "Desconocido"}
              </Badge>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
