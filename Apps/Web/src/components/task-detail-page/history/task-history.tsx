import { toResult } from "@/lib/api/action-result";
import { serverHistory } from "@/lib/api/server";
import HistorySection from "./history-section";

/** Carga el historial aparte, para que un fallo no impida ver la tarea. */
export default async function TaskHistory({ taskId }: { taskId: string }) {
  return (
    <HistorySection taskId={taskId} latest={await toResult(() => serverHistory.list(taskId))} />
  );
}
