"use client";

import { useOptimistic, useState, useTransition, type ReactNode } from "react";
import { useRouter } from "next/navigation";
import { changeTaskStatus } from "@/actions/tasks-actions";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { toast } from "@/components/ui/toast";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import type { CustomFieldResponse } from "@/lib/api/custom-fields";
import { hasStatus, withStatus, type StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import { affectsTask } from "@/lib/realtime";
import TaskHeader, { getParentPath } from "./task-header";
import TaskChangesNotice from "./task-changes-notice";
import TaskProperties from "./task-properties";
import TaskSubtasks from "./task-subtasks";

export default function TaskDetail({
  task,
  subtasks,
  statuses,
  customFields,
  followers,
  checklists,
  dependencies,
  links,
  attachments,
  comments,
  history,
}: {
  task: TaskResponse;
  subtasks: TaskResponse[];
  statuses: StatusOption[];
  /** Campos personalizados del proyecto. */
  customFields: CustomFieldResponse[];
  /** Dato de los seguidores, que se carga aparte. */
  followers: ReactNode;
  /** Sección de listas de verificación, que se carga aparte. */
  checklists: ReactNode;
  /** Sección de dependencias, que se carga aparte. */
  dependencies: ReactNode;
  /** Sección de tareas relacionadas, que se carga aparte. */
  links: ReactNode;
  /** Sección de archivos, que se carga aparte. */
  attachments: ReactNode;
  /** Sección de comentarios, que se carga aparte. */
  comments: ReactNode;
  /** Sección del historial, que se carga aparte. */
  history: ReactNode;
}) {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);
  // El estatus cambia de inmediato y regresa solo si la API lo rechaza.
  const [shownTask, setStatus] = useOptimistic(task, withStatus);

  const hasChanges = useRealtimeRefresh((event) => affectsTask(event, task));

  function reload() {
    startTransition(() => router.refresh());
  }

  function handleStatusChange(next: StatusOption) {
    if (hasStatus(shownTask, next)) return;

    startTransition(async () => {
      setStatus(next);
      const result = await changeTaskStatus(task.id, next.value).catch(() => null);

      if (result?.ok) {
        reload();
      } else {
        toast.add({
          title: "No se pudo cambiar el estatus",
          description: result?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  function openCopy(copy: TaskResponse) {
    startTransition(() => {
      router.push(`/tasks/${copy.id}`);
    });
  }

  function leave() {
    startTransition(() => {
      router.replace(getParentPath(task));
      router.refresh();
    });
  }

  return (
    <article className="flex flex-col gap-6">
      {hasChanges && !formOpen && <TaskChangesNotice taskId={task.id} />}
      <TaskHeader
        task={shownTask}
        onEdit={() => setFormOpen(true)}
        onStatusChange={handleStatusChange}
        onDuplicated={openCopy}
        onConverted={reload}
        onDeleted={leave}
      />
      {/* En pantallas angostas, los datos van antes para no quedar debajo de un texto largo. */}
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_18rem]">
        <aside aria-label="Datos de la tarea" className="lg:order-last">
          <TaskProperties
            task={shownTask}
            statuses={statuses}
            customFields={customFields}
            followers={followers}
            onStatusChange={handleStatusChange}
          />
        </aside>
        <div className="flex min-w-0 flex-col gap-6">
          <section aria-labelledby="task-description-title" className="flex min-w-0 flex-col gap-2">
            <h2 id="task-description-title" className="font-semibold">
              Descripción
            </h2>
            {task.description ? (
              <p className="max-w-3xl text-sm wrap-anywhere whitespace-pre-line">
                {task.description}
              </p>
            ) : (
              <p className="text-sm text-muted-foreground">Sin descripción</p>
            )}
          </section>
          {!task.parentTaskId && (
            <TaskSubtasks task={task} subtasks={subtasks} onChanged={reload} />
          )}
          {checklists}
          {dependencies}
          {links}
          {attachments}
          {comments}
          {history}
        </div>
      </div>
      <TaskFormDrawer open={formOpen} onOpenChange={setFormOpen} task={task} onSaved={reload} />
    </article>
  );
}
