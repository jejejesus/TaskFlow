import { toResult } from "@/lib/api/action-result";
import { serverChecklists } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import ChecklistsSection from "./checklists-section";

/** Carga las listas de verificación aparte, para que un fallo no impida ver la tarea. */
export default async function TaskChecklists({ task }: { task: TaskResponse }) {
  return (
    <ChecklistsSection
      taskId={task.id}
      readOnly={task.readOnly ?? false}
      result={await toResult(() => serverChecklists.list(task.id))}
    />
  );
}
