import { restoreTask } from "@/actions/trash-actions";
import { toast } from "@/components/ui/toast";
import { publishRealtimeEvent } from "@/lib/realtime";

type RestorableTask = {
  id: string;
  title: string;
  parentTaskId: string | null;
  projectId: string | null;
};

/** Saca la tarea de la papelera, avisa el resultado y actualiza lo que muestra esta pestaña. */
export async function restoreTaskFromTrash(task: RestorableTask): Promise<boolean> {
  const result = await restoreTask(task.id).catch(() => null);
  if (!result?.ok) {
    toast.add({
      title: "No se pudo restaurar la tarea",
      description: result?.error ?? "No se pudo conectar con el servidor.",
      type: "error",
      priority: "high",
    });
    return false;
  }

  toast.add({ title: "Tarea restaurada", description: task.title, type: "success" });
  // Quien la restauró pudo cambiar de página, así que no hay a quién avisarle directamente.
  publishRealtimeEvent({
    type: "task",
    taskId: task.id,
    parentTaskId: task.parentTaskId,
    projectId: task.projectId,
  });
  return true;
}

/** Avisa que la tarea se eliminó y ofrece deshacerlo. */
export function notifyTaskDeleted(task: RestorableTask) {
  const id = toast.add({
    title: "Tarea movida a la papelera",
    description: task.title,
    type: "success",
    timeout: 10_000,
    actionProps: {
      children: "Deshacer",
      onClick: () => {
        toast.close(id);
        void restoreTaskFromTrash(task);
      },
    },
  });
}
