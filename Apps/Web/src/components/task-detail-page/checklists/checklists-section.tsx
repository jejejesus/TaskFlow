"use client";

import { useOptimistic, useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import { createChecklist } from "@/actions/checklists-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import {
  CHECKLIST_NAME_MAX_LENGTH,
  MAX_CHECKLISTS_PER_TASK,
  type ChecklistResponse,
} from "@/lib/api/checklists";
import Checklist from "./checklist";
import { applyChecklistChange, type ChecklistChange } from "./checklist-changes";
import TextForm from "./text-form";

/** Guarda un cambio. Con `change`, se ve de inmediato y se deshace solo si la API lo rechaza. */
export type SaveChecklist = (
  request: () => Promise<ActionResult<unknown>>,
  change?: ChecklistChange,
) => Promise<boolean>;

/** Listas de verificación de una tarea. En solo lectura no aparece si no hay ninguna. */
export default function ChecklistsSection({
  taskId,
  readOnly,
  result,
}: {
  taskId: string;
  readOnly: boolean;
  result: ActionResult<ChecklistResponse[]>;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const [adding, setAdding] = useState(false);
  const [checklists, applyChange] = useOptimistic(
    result.ok ? result.data : [],
    applyChecklistChange,
  );

  function reload() {
    startTransition(() => router.refresh());
  }

  const save: SaveChecklist = (request, change) =>
    new Promise((resolve) => {
      startTransition(async () => {
        if (change) applyChange(change);
        const saved = await request().catch(() => null);
        resolve(saved?.ok ?? false);

        if (saved?.ok) {
          reload();
        } else {
          toast.add({
            title: "No se pudo guardar el cambio",
            description: saved?.error ?? "No se pudo conectar con el servidor.",
            type: "error",
            priority: "high",
          });
        }
      });
    });

  if (readOnly && result.ok && checklists.length === 0) return null;

  return (
    <section aria-labelledby="task-checklists-title" className="flex min-w-0 flex-col gap-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="task-checklists-title" className="font-semibold">
          Listas de verificación
        </h2>
        {!readOnly && result.ok && !adding && (
          <Button
            variant="outline"
            disabled={checklists.length >= MAX_CHECKLISTS_PER_TASK}
            title={
              checklists.length >= MAX_CHECKLISTS_PER_TASK
                ? `El máximo es de ${MAX_CHECKLISTS_PER_TASK} listas por tarea`
                : undefined
            }
            onClick={() => setAdding(true)}
          >
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Agregar lista
          </Button>
        )}
      </div>
      {!result.ok ? (
        <>
          <Alert variant="destructive" className="max-w-md" role="alert">
            <AlertTitle>Error al cargar las listas de verificación</AlertTitle>
            <AlertDescription>{result.error}</AlertDescription>
          </Alert>
          <Button variant="outline" className="self-start" disabled={pending} onClick={reload}>
            Reintentar
          </Button>
        </>
      ) : (
        <>
          {checklists.length === 0 && !adding && (
            <p className="text-sm text-muted-foreground">Sin listas de verificación</p>
          )}
          {checklists.map((checklist, index) => (
            <Checklist
              key={checklist.id}
              taskId={taskId}
              checklist={checklist}
              isFirst={index === 0}
              isLast={index === checklists.length - 1}
              readOnly={readOnly}
              onSave={save}
              onDeleted={reload}
            />
          ))}
          {adding && (
            <div className="rounded-lg border p-3">
              <TextForm
                label="Nombre de la lista"
                placeholder="Por ejemplo, Antes de publicar"
                maxLength={CHECKLIST_NAME_MAX_LENGTH}
                submitLabel="Crear lista"
                onCancel={() => setAdding(false)}
                onSubmit={async (name) => {
                  const saved = await save(() => createChecklist(taskId, name));
                  if (saved) setAdding(false);
                  return saved;
                }}
              />
            </div>
          )}
        </>
      )}
    </section>
  );
}
