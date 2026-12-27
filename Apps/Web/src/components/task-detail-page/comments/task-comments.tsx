import { toResult } from "@/lib/api/action-result";
import { serverComments, serverProjects } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import CommentsSection from "./comments-section";

/** Carga los comentarios aparte, para que un fallo no impida ver la tarea. */
export default async function TaskComments({ task }: { task: TaskResponse }) {
  const [comments, teamId] = await Promise.all([
    toResult(() => serverComments.list(task.id)),
    // Solo hace falta para sugerir menciones.
    task.projectId && !task.readOnly
      ? serverProjects.get(task.projectId).then(
          (project) => project.teamId,
          () => null,
        )
      : null,
  ]);

  return (
    <CommentsSection
      taskId={task.id}
      teamId={teamId}
      readOnly={task.readOnly ?? false}
      initial={comments}
    />
  );
}
