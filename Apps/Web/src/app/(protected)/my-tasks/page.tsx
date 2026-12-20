import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { CheckListIcon } from "@hugeicons/core-free-icons";
import TasksList from "@/components/my-tasks-page/section-tasks-list";
import ViewTasks from "@/components/my-tasks-page/tasks-view";
import type { TaskSearchParams } from "@/lib/api/tasks";

export default function MyTasksPage({
  searchParams,
}: {
  searchParams: Promise<TaskSearchParams>;
}) {
  return (
    <main className="flex flex-1 flex-col p-2 min-h-0">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={CheckListIcon} size={30} />
          Mis tareas
        </h1>
      </header>
      <Suspense>
        <ViewTasks list={<TasksList searchParams={searchParams} />} />
      </Suspense>
    </main>
  );
}
