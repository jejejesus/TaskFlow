import { toResult } from "@/lib/api/action-result";
import { serverLinks } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import LinksSection from "./links-section";

/** Carga los vínculos aparte, para que un fallo no impida ver la tarea. */
export default async function TaskLinks({ task }: { task: TaskResponse }) {
  return (
    <LinksSection
      task={task}
      readOnly={task.readOnly ?? false}
      result={await toResult(() => serverLinks.list(task.id))}
    />
  );
}
