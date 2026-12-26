"use client";

import { useOptimistic, useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { changeTaskStatus } from "@/actions/tasks-actions";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { toast } from "@/components/ui/toast";
import type { TaskCurrentStatus, TaskResponse } from "@/lib/api/tasks";
import TaskHeader from "./task-header";
import TaskProperties from "./task-properties";

export default function TaskDetail({ task }: { task: TaskResponse }) {
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);
  // El estatus cambia de inmediato y regresa solo si la API lo rechaza.
  const [status, setStatus] = useOptimistic(task.status);
  const shownTask = { ...task, status };

  function reload() {
    startTransition(() => router.refresh());
  }

  function handleStatusChange(next: TaskCurrentStatus) {
    if (next === status) return;

    startTransition(async () => {
      setStatus(next);
      const result = await changeTaskStatus(task.id, next).catch(() => null);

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
      router.replace(task.projectId ? `/projects/${task.projectId}` : "/my-tasks");
      router.refresh();
    });
  }

  return (
    <article className="flex flex-col gap-6">
      <TaskHeader
        task={shownTask}
        onEdit={() => setFormOpen(true)}
        onStatusChange={handleStatusChange}
        onDuplicated={openCopy}
        onDeleted={leave}
      />
      {/* En pantallas angostas, los datos van antes para no quedar debajo de un texto largo. */}
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_18rem]">
        <aside aria-label="Datos de la tarea" className="lg:order-last">
          <TaskProperties task={shownTask} onStatusChange={handleStatusChange} />
        </aside>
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
      </div>
      <TaskFormDrawer open={formOpen} onOpenChange={setFormOpen} task={task} onSaved={reload} />
    </article>
  );
}
