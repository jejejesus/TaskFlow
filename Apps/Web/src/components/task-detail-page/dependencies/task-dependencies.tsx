import { toResult } from "@/lib/api/action-result";
import { serverDependencies } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import DependenciesSection from "./dependencies-section";

/** Carga las dependencias aparte, para que un fallo no impida ver la tarea. */
export default async function TaskDependencies({ task }: { task: TaskResponse }) {
  return (
    <DependenciesSection
      taskId={task.id}
      readOnly={task.readOnly ?? false}
      result={await toResult(() => serverDependencies.list(task.id))}
    />
  );
}
