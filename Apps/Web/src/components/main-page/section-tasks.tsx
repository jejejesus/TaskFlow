import Link from "next/link";
import CreateTaskButton from "@/components/main-page/create-task-button";
import RefreshButton from "@/components/main-page/refresh-button";
import LocalDateTime from "@/components/local-datetime";
import { TaskStatusBadge } from "@/components/status-label";
import TaskAssignees from "@/components/task-assignees";
import TaskDueBadge from "@/components/task-due-badge";
import TaskIdentifier from "@/components/task-identifier";
import { TaskResponse } from "@/lib/api/tasks";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon, Calendar05Icon } from "@hugeicons/core-free-icons";
import { Spinner } from "@/components/ui/spinner";

export default function Tasks({
  tasks,
  loading = false,
}: {
  tasks: TaskResponse[];
  loading?: boolean;
}) {
  return (
    <section className="flex min-w-0 flex-1 flex-col p-3 xl:col-span-2">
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
            <CreateTaskButton />
            <RefreshButton />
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
                <p className="truncate py-1">
                  <Link href={`/tasks/${task.id}`} className="hover:underline">
                    {task.title}
                  </Link>
                </p>
                <div className="flex flex-wrap items-center gap-x-3 text-sm text-muted-foreground">
                  <TaskIdentifier task={task} className="text-sm" />
                  <p className="flex gap-1">
                    <HugeiconsIcon icon={Calendar05Icon} size={19} />
                    <LocalDateTime value={task.dueDate} />
                  </p>
                </div>
              </div>
              <div className="flex flex-wrap items-center gap-2">
                <TaskDueBadge task={task} />
                <TaskStatusBadge task={task} />
                <TaskAssignees assignees={task.assignees} />
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
