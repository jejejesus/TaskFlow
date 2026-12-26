import { Suspense } from "react";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import TaskDetail from "@/components/task-detail-page/task-detail";
import TaskNotFound from "@/components/task-detail-page/task-not-found";
import { getErrorMessage, isGuid } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverTasks } from "@/lib/api/server";
import { getReadOnlyProjectIds, markReadOnlyTasks } from "@/lib/api/workspace";

async function TaskData({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  if (!isGuid(id)) return <TaskNotFound />;

  try {
    const [task, readOnlyProjects] = await Promise.all([
      serverTasks.get(id),
      getReadOnlyProjectIds(),
    ]);
    const [shownTask] = markReadOnlyTasks([task], readOnlyProjects);
    return <TaskDetail key={id} task={shownTask} />;
  } catch (error) {
    // La API responde 404 tanto si no existe como si la persona no tiene acceso.
    if (error instanceof ApiError && (error.status === 404 || error.status === 403)) {
      return <TaskNotFound />;
    }
    return <ProjectsError message={getErrorMessage(error)} />;
  }
}

export default function TaskPage({ params }: PageProps<"/tasks/[id]">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <Suspense fallback={<ProjectsLoading label="Cargando tarea..." />}>
        <TaskData params={params} />
      </Suspense>
    </main>
  );
}
