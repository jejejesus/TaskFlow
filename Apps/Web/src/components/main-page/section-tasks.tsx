import Link from "next/link";
import { Badge } from "@/components/ui/badge";
import { LocalDate } from "@/components/local-date";
import { TaskResponse } from "@/lib/api/tasks";
import { statusLabels, statusStyles } from "@/lib/util/constants";

export default function Tasks({
  tasks,
  loading = false,
}: {
  tasks: TaskResponse[];
  loading?: boolean;
}) {
  return (
    <section className="p-3 xl:col-span-2">
      <div className="pb-3">
        <Link
          className="font-semibold hover:text-primary hover:underline"
          href="/my-tasks?view=list"
        >
          Tareas
        </Link>
      </div>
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
    </section>
  );
}
