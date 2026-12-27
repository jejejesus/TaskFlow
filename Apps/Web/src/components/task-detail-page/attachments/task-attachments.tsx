import { toResult } from "@/lib/api/action-result";
import { serverAttachments } from "@/lib/api/server";
import type { TaskResponse } from "@/lib/api/tasks";
import AttachmentsSection from "./attachments-section";

/** Carga los archivos aparte, para que un fallo no impida ver la tarea. */
export default async function TaskAttachments({ task }: { task: TaskResponse }) {
  return (
    <AttachmentsSection
      taskId={task.id}
      readOnly={task.readOnly ?? false}
      initial={await toResult(() => serverAttachments.list(task.id))}
    />
  );
}
