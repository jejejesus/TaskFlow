import { toResult } from "@/lib/api/action-result";
import { serverFollowers, serverProjects } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import FollowersProperty from "./followers-property";

/**
 * Carga los seguidores aparte, para que un fallo no impida ver la tarea. En las tareas personales
 * no aparecen, porque solo las ve su dueño.
 */
export default async function TaskFollowers({ task }: { task: TaskResponse }) {
  const { projectId } = task;
  if (!projectId) return null;

  const [followers, project] = await Promise.all([
    toResult(() => serverFollowers.list(task.id)),
    toResult(() => serverProjects.get(projectId)),
  ]);
  if (project.ok && project.data.teamId === null) return null;

  return <FollowersProperty taskId={task.id} result={followers} />;
}
