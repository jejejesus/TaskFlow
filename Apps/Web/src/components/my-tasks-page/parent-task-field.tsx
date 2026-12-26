"use client";

import { useEffect, useState } from "react";
import { listParentCandidates } from "@/actions/tasks-actions";
import {
  Combobox,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxInput,
  ComboboxItem,
  ComboboxList,
} from "@/components/ui/combobox";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import type { ParentTask, TaskResponse } from "@/lib/api/tasks";

/** Busca por título entre las tareas principales del mismo proyecto. */
export default function ParentTaskField({
  task,
  value,
  onValueChange,
}: {
  task: Pick<TaskResponse, "id" | "projectId">;
  value: ParentTask | null;
  onValueChange: (parent: ParentTask | null) => void;
}) {
  const [candidates, setCandidates] = useState<ParentTask[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const { id, projectId } = task;

  useEffect(() => {
    let ignore = false;

    void listParentCandidates({ id, projectId })
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        if (result.ok) setCandidates(result.data);
        else setError(result.error);
      });

    return () => {
      ignore = true;
    };
  }, [id, projectId]);

  return (
    <Field>
      <FieldLabel htmlFor="parent-task">Tarea principal</FieldLabel>
      <Combobox
        items={candidates ?? []}
        value={value}
        onValueChange={onValueChange}
        itemToStringLabel={(candidate) => candidate.title}
        isItemEqualToValue={(candidate, selected) => candidate.id === selected.id}
        disabled={candidates === null}
      >
        <ComboboxInput
          id="parent-task"
          className="w-full"
          placeholder={candidates || error ? "Buscar tarea..." : "Cargando tareas..."}
          disabled={candidates === null}
        />
        <ComboboxContent>
          <ComboboxEmpty>No hay tareas que coincidan.</ComboboxEmpty>
          <ComboboxList>
            {(candidate: ParentTask) => (
              <ComboboxItem key={candidate.id} value={candidate}>
                <span className="grid min-w-0 pr-6">
                  <span className="truncate font-medium">{candidate.title}</span>
                  {candidate.listName && (
                    <span className="truncate text-muted-foreground">{candidate.listName}</span>
                  )}
                </span>
              </ComboboxItem>
            )}
          </ComboboxList>
        </ComboboxContent>
      </Combobox>
      {error && <FieldError>No se pudieron cargar las tareas. {error}</FieldError>}
    </Field>
  );
}
