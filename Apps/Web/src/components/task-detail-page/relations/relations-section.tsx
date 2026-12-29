"use client";

import { useRef, useState, useTransition, type ReactNode } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, Cancel01Icon } from "@hugeicons/core-free-icons";
import ConfirmPopover from "@/components/confirm-popover";
import { TaskStatusBadge } from "@/components/status-label";
import TaskIdentifier from "@/components/task-identifier";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import type { RelatedTaskResponse } from "@/lib/api/dependencies";
import RelationFields, { type SearchCandidates } from "./relation-fields";

export interface Relation<T extends number> {
  id: string;
  type: T;
  /** La otra tarea. */
  task: RelatedTaskResponse;
}

/** Cómo se le dice a la relación en cada texto. */
export interface RelationTexts {
  heading: string;
  empty: string;
  loadError: string;
  add: string;
  added: string;
  /** Pregunta para confirmar que se quita. */
  removeQuestion: string;
  removed: string;
  /** Va seguido del título de la otra tarea. */
  removeLabel: string;
}

type RemoveRelation = (taskId: string, id: string) => Promise<ActionResult<void>>;

/**
 * Relaciones de una tarea con otras, agrupadas por tipo: las dependencias y los vínculos. En solo
 * lectura no aparece si no hay ninguna.
 */
export default function RelationsSection<T extends number>({
  id,
  texts,
  types,
  labels,
  taskId,
  readOnly,
  result,
  searchCandidates,
  onAdd,
  onRemove,
  onOpen,
  extraFields,
}: {
  /** Prefijo de los identificadores de la sección. */
  id: string;
  texts: RelationTexts;
  /** En el orden en que se ven; el primero es el predeterminado. */
  types: T[];
  labels: Record<T, string>;
  taskId: string;
  readOnly: boolean;
  result: ActionResult<Relation<T>[]>;
  searchCandidates: SearchCandidates;
  onAdd: (type: T, other: RelatedTaskResponse) => Promise<ActionResult<unknown>>;
  onRemove: RemoveRelation;
  /** Se abrió el formulario para agregar. */
  onOpen?: () => void;
  /** Campos propios de lo que se está agregando. */
  extraFields?: (type: T, other: RelatedTaskResponse) => ReactNode;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const addRef = useRef<HTMLButtonElement>(null);
  const [addOpen, setAddOpen] = useState(false);
  const [type, setType] = useState(types[0]);
  const [other, setOther] = useState<RelatedTaskResponse | null>(null);

  function reload() {
    startTransition(() => router.refresh());
  }

  function openAdd() {
    setType(types[0]);
    setOther(null);
    onOpen?.();
    setAddOpen(true);
  }

  if (readOnly && result.ok && result.data.length === 0) return null;

  return (
    <section aria-labelledby={`${id}-title`} className="flex min-w-0 flex-col gap-2">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id={`${id}-title`} className="font-semibold">
          {texts.heading}
        </h2>
        {!readOnly && (
          <Button ref={addRef} variant="outline" onClick={openAdd}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            {texts.add}
          </Button>
        )}
      </div>
      {!result.ok ? (
        <>
          <Alert variant="destructive" className="max-w-md" role="alert">
            <AlertTitle>{texts.loadError}</AlertTitle>
            <AlertDescription>{result.error}</AlertDescription>
          </Alert>
          <Button variant="outline" className="self-start" disabled={pending} onClick={reload}>
            Reintentar
          </Button>
        </>
      ) : result.data.length === 0 ? (
        <p className="text-sm text-muted-foreground">{texts.empty}</p>
      ) : (
        types.map((item) => (
          <RelationList
            key={item}
            label={labels[item]}
            texts={texts}
            taskId={taskId}
            readOnly={readOnly}
            relations={result.data.filter((relation) => relation.type === item)}
            onRemove={onRemove}
            onRemoved={reload}
          />
        ))
      )}
      <ConfirmPopover
        open={addOpen}
        onOpenChange={setAddOpen}
        anchor={addRef}
        title={texts.add}
        description="Elige una tarea del mismo equipo o, si es personal, otra tuya."
        confirmLabel="Agregar"
        confirmDisabled={other === null}
        variant="default"
        onConfirm={async () =>
          other ? onAdd(type, other) : { ok: false, error: "Elige una tarea." }
        }
        onConfirmed={() => {
          toast.add({ title: texts.added, description: other?.title, type: "success" });
          reload();
        }}
      >
        <RelationFields
          id={id}
          taskId={taskId}
          types={types}
          labels={labels}
          searchCandidates={searchCandidates}
          type={type}
          onTypeChange={setType}
          value={other}
          onValueChange={setOther}
        />
        {other && extraFields?.(type, other)}
      </ConfirmPopover>
    </section>
  );
}

function RelationList({
  label,
  texts,
  taskId,
  readOnly,
  relations,
  onRemove,
  onRemoved,
}: {
  label: string;
  texts: RelationTexts;
  taskId: string;
  readOnly: boolean;
  relations: Pick<Relation<number>, "id" | "task">[];
  onRemove: RemoveRelation;
  onRemoved: () => void;
}) {
  if (relations.length === 0) return null;

  return (
    <div className="flex min-w-0 flex-col gap-1">
      <h3 className="text-sm text-muted-foreground">{label}</h3>
      <ul aria-label={label} className="divide-y rounded-lg border">
        {relations.map(({ id, task }) => (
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
              <RemoveButton
                texts={texts}
                title={task.title}
                onRemove={() => onRemove(taskId, id)}
                onRemoved={onRemoved}
              />
            )}
          </li>
        ))}
      </ul>
    </div>
  );
}

function RemoveButton({
  texts,
  title,
  onRemove,
  onRemoved,
}: {
  texts: RelationTexts;
  title: string;
  onRemove: () => Promise<ActionResult<void>>;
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
        aria-label={`${texts.removeLabel} ${title}`}
        onClick={() => setOpen(true)}
      >
        <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
      </Button>
      <ConfirmPopover
        open={open}
        onOpenChange={setOpen}
        anchor={ref}
        title={texts.removeQuestion}
        description={`"${title}" no se elimina.`}
        confirmLabel="Quitar"
        onConfirm={onRemove}
        onConfirmed={() => {
          toast.add({ title: texts.removed, description: title, type: "success" });
          onRemoved();
        }}
      />
    </>
  );
}
