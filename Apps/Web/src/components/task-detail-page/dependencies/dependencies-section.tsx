"use client";

import { useRef, useState, useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, Cancel01Icon } from "@hugeicons/core-free-icons";
import { addDependency, removeDependency } from "@/actions/dependencies-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { TaskStatusBadge } from "@/components/status-label";
import TaskIdentifier from "@/components/task-identifier";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import {
  dependencyTypeLabels,
  TaskDependencyType,
  type RelatedTaskResponse,
  type TaskDependencyResponse,
} from "@/lib/api/dependencies";
import DependencyFields from "./dependency-fields";

/** Tareas a las que espera y tareas que bloquea. En solo lectura no aparece si no hay ninguna. */
export default function DependenciesSection({
  taskId,
  readOnly,
  result,
}: {
  taskId: string;
  readOnly: boolean;
  result: ActionResult<TaskDependencyResponse[]>;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const addRef = useRef<HTMLButtonElement>(null);
  const [addOpen, setAddOpen] = useState(false);
  const [type, setType] = useState(TaskDependencyType.WaitsFor);
  const [other, setOther] = useState<RelatedTaskResponse | null>(null);

  function reload() {
    startTransition(() => router.refresh());
  }

  function openAdd() {
    setType(TaskDependencyType.WaitsFor);
    setOther(null);
    setAddOpen(true);
  }

  if (readOnly && result.ok && result.data.length === 0) return null;

  return (
    <section aria-labelledby="task-dependencies-title" className="flex min-w-0 flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="task-dependencies-title" className="font-semibold">
          Dependencias
        </h2>
        {!readOnly && (
          <Button ref={addRef} variant="outline" onClick={openAdd}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Agregar dependencia
          </Button>
        )}
      </div>
      {!result.ok ? (
        <>
          <Alert variant="destructive" className="max-w-md" role="alert">
            <AlertTitle>Error al cargar las dependencias</AlertTitle>
            <AlertDescription>{result.error}</AlertDescription>
          </Alert>
          <Button variant="outline" className="self-start" disabled={pending} onClick={reload}>
            Reintentar
          </Button>
        </>
      ) : result.data.length === 0 ? (
        <p className="text-sm text-muted-foreground">Sin dependencias</p>
      ) : (
        [TaskDependencyType.WaitsFor, TaskDependencyType.Blocks].map((item) => (
          <DependencyList
            key={item}
            label={dependencyTypeLabels[item]}
            taskId={taskId}
            readOnly={readOnly}
            dependencies={result.data.filter((dependency) => dependency.type === item)}
            onRemoved={reload}
          />
        ))
      )}
      <ConfirmPopover
        open={addOpen}
        onOpenChange={setAddOpen}
        anchor={addRef}
        title="Agregar dependencia"
        description="Elige una tarea del mismo equipo o, si es personal, otra tuya."
        confirmLabel="Agregar"
        confirmDisabled={other === null}
        variant="default"
        onConfirm={async () =>
          other ? addDependency(taskId, type, other.id) : { ok: false, error: "Elige una tarea." }
        }
        onConfirmed={() => {
          toast.add({ title: "Dependencia agregada", description: other?.title, type: "success" });
          reload();
        }}
      >
        <DependencyFields
          taskId={taskId}
          type={type}
          onTypeChange={setType}
          value={other}
          onValueChange={setOther}
        />
      </ConfirmPopover>
    </section>
  );
}

function DependencyList({
  label,
  taskId,
  readOnly,
  dependencies,
  onRemoved,
}: {
  label: string;
  taskId: string;
  readOnly: boolean;
  dependencies: TaskDependencyResponse[];
  onRemoved: () => void;
}) {
  if (dependencies.length === 0) return null;

  return (
    <div className="flex min-w-0 flex-col gap-1">
      <h3 className="text-sm text-muted-foreground">{label}</h3>
      <ul aria-label={label} className="divide-y rounded-lg border">
        {dependencies.map(({ id, task }) => (
          <li key={id} className="flex items-center gap-2 px-3 py-2">
            <div className="flex min-w-0 flex-1 flex-wrap items-center justify-between gap-x-3 gap-y-1">
              <div className="min-w-0">
                <Link href={`/tasks/${task.id}`} className="text-sm wrap-anywhere hover:underline">
                  {task.title}
                </Link>
                {task.parentTaskTitle && (
                  <p className="text-xs wrap-anywhere text-muted-foreground">
                    Subtarea de {task.parentTaskTitle}
                  </p>
                )}
              </div>
              <div className="flex min-w-0 flex-wrap items-center gap-2 text-xs text-muted-foreground">
                <TaskIdentifier task={task} />
                <TaskStatusBadge task={task} />
              </div>
            </div>
            {!readOnly && (
              <RemoveButton taskId={taskId} id={id} title={task.title} onRemoved={onRemoved} />
            )}
          </li>
        ))}
      </ul>
    </div>
  );
}

function RemoveButton({
  taskId,
  id,
  title,
  onRemoved,
}: {
  taskId: string;
  id: string;
  title: string;
  onRemoved: () => void;
}) {
  const ref = useRef<HTMLButtonElement>(null);
  const [open, setOpen] = useState(false);

  return (
    <>
      <Button
        ref={ref}
        variant="ghost"
        size="icon"
        className="size-8"
        aria-label={`Quitar dependencia con ${title}`}
        onClick={() => setOpen(true)}
      >
        <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
      </Button>
      <ConfirmPopover
        open={open}
        onOpenChange={setOpen}
        anchor={ref}
        title="¿Quitar dependencia?"
        description={`"${title}" no se elimina.`}
        confirmLabel="Quitar"
        onConfirm={() => removeDependency(taskId, id)}
        onConfirmed={() => {
          toast.add({ title: "Dependencia quitada", description: title, type: "success" });
          onRemoved();
        }}
      />
    </>
  );
}
