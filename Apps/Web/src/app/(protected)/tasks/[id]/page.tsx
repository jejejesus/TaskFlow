import { Suspense } from "react";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import AttachmentsLoading from "@/components/task-detail-page/attachments/attachments-loading";
import TaskAttachments from "@/components/task-detail-page/attachments/task-attachments";
import TaskChecklists from "@/components/task-detail-page/checklists/task-checklists";
import CommentsLoading from "@/components/task-detail-page/comments/comments-loading";
import TaskComments from "@/components/task-detail-page/comments/task-comments";
import TaskDependencies from "@/components/task-detail-page/dependencies/task-dependencies";
import FollowersLoading from "@/components/task-detail-page/followers/followers-loading";
import TaskFollowers from "@/components/task-detail-page/followers/task-followers";
import HistoryLoading from "@/components/task-detail-page/history/history-loading";
import TaskHistory from "@/components/task-detail-page/history/task-history";
import TaskLinks from "@/components/task-detail-page/links/task-links";
import RelationsLoading from "@/components/task-detail-page/relations/relations-loading";
import TaskDetail from "@/components/task-detail-page/task-detail";
import TaskInTrash from "@/components/task-detail-page/task-in-trash";
import TaskNotFound from "@/components/task-detail-page/task-not-found";
import { getErrorMessage, isGuid } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverCustomFields, serverStatuses, serverTasks, serverTrash } from "@/lib/api/server";
import { groupStatusOptions, toStatusOption } from "@/lib/api/statuses";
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
    const [statuses, subtasks, customFields] = await Promise.all([
      task.projectId
        ? serverStatuses.list(task.projectId).then((items) => items.map(toStatusOption))
        : groupStatusOptions,
      task.subtaskCount > 0 ? serverTasks.subtasks(id) : [],
      task.projectId ? serverCustomFields.list(task.projectId) : [],
    ]);
    return (
      <TaskDetail
        key={id}
        task={shownTask}
        subtasks={markReadOnlyTasks(subtasks, readOnlyProjects)}
        statuses={statuses}
        customFields={customFields}
        followers={
          <Suspense fallback={shownTask.projectId && <FollowersLoading />}>
            <TaskFollowers task={shownTask} />
          </Suspense>
        }
        checklists={
          <Suspense fallback={<RelationsLoading label="Cargando listas de verificación..." />}>
            <TaskChecklists task={shownTask} />
          </Suspense>
        }
        dependencies={
          <Suspense fallback={<RelationsLoading label="Cargando dependencias..." />}>
            <TaskDependencies task={shownTask} />
          </Suspense>
        }
        links={
          <Suspense fallback={<RelationsLoading label="Cargando tareas relacionadas..." />}>
            <TaskLinks task={shownTask} />
          </Suspense>
        }
        attachments={
          <Suspense fallback={<AttachmentsLoading />}>
            <TaskAttachments task={shownTask} />
          </Suspense>
        }
        comments={
          <Suspense fallback={<CommentsLoading />}>
            <TaskComments task={shownTask} />
          </Suspense>
        }
        history={
          <Suspense fallback={<HistoryLoading />}>
            <TaskHistory taskId={id} />
          </Suspense>
        }
      />
    );
  } catch (error) {
    // La API responde 404 tanto si no existe como si la persona no tiene acceso.
    if (error instanceof ApiError && (error.status === 404 || error.status === 403)) {
      const trashedTask = await serverTrash.get(id).catch(() => null);
      return trashedTask ? <TaskInTrash task={trashedTask} /> : <TaskNotFound />;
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
