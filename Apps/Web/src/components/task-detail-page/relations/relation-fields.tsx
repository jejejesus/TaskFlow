import { useEffect, useState } from "react";
import {
  Combobox,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxInput,
  ComboboxItem,
  ComboboxList,
} from "@/components/ui/combobox";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { ActionResult } from "@/lib/api/action-result";
import { DEPENDENCY_SEARCH_MAX_LENGTH, type RelatedTaskResponse } from "@/lib/api/dependencies";

export type SearchCandidates = (
  taskId: string,
  search: string,
) => Promise<ActionResult<RelatedTaskResponse[]>>;

/** Tipo de relación y la otra tarea, que se busca en la API. */
export default function RelationFields<T extends number>({
  id,
  taskId,
  types,
  labels,
  searchCandidates,
  type,
  onTypeChange,
  value,
  onValueChange,
}: {
  /** Prefijo de los identificadores de los campos. */
  id: string;
  taskId: string;
  types: T[];
  labels: Record<T, string>;
  searchCandidates: SearchCandidates;
  type: T;
  onTypeChange: (type: T) => void;
  value: RelatedTaskResponse | null;
  onValueChange: (task: RelatedTaskResponse | null) => void;
}) {
  const [search, setSearch] = useState("");
  const [loaded, setLoaded] = useState<{ search: string; tasks: RelatedTaskResponse[] } | null>(
    null,
  );
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let ignore = false;
    const timer = setTimeout(
      () => {
        void searchCandidates(taskId, search)
          .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
          .then((result) => {
            if (ignore) return;
            setError(result.ok ? null : result.error);
            if (result.ok) setLoaded({ search, tasks: result.data });
          });
      },
      search ? 250 : 0,
    );

    return () => {
      ignore = true;
      clearTimeout(timer);
    };
  }, [searchCandidates, taskId, search]);

  return (
    <>
      <Field>
        <FieldLabel htmlFor={`${id}-type`}>Esta tarea</FieldLabel>
        <Select
          value={String(type)}
          onValueChange={(next) => {
            if (next) onTypeChange(Number(next) as T);
          }}
        >
          <SelectTrigger id={`${id}-type`} className="w-full">
            <SelectValue>{(selected: string) => labels[Number(selected) as T]}</SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectGroup>
              {types.map((option) => (
                <SelectItem key={option} value={String(option)}>
                  {labels[option]}
                </SelectItem>
              ))}
            </SelectGroup>
          </SelectContent>
        </Select>
      </Field>
      <Field>
        <FieldLabel htmlFor={`${id}-task`}>Tarea</FieldLabel>
        <Combobox
          items={loaded?.tasks ?? []}
          // La API ya filtró, también por identificadores anteriores.
          filter={null}
          value={value}
          onValueChange={onValueChange}
          onInputValueChange={(text, { reason }) => {
            // Al elegir una, el campo muestra su título, que no es una búsqueda.
            if (reason === "input-change" || reason === "input-clear") setSearch(text.trim());
          }}
          itemToStringLabel={(task) => task.title}
          isItemEqualToValue={(task, selected) => task.id === selected.id}
        >
          <ComboboxInput
            id={`${id}-task`}
            className="w-full"
            placeholder="Título o identificador"
            maxLength={DEPENDENCY_SEARCH_MAX_LENGTH}
          />
          <ComboboxContent>
            <ComboboxEmpty>
              {loaded?.search === search ? "No hay tareas que coincidan." : "Buscando..."}
            </ComboboxEmpty>
            <ComboboxList>
              {(task: RelatedTaskResponse) => (
                <ComboboxItem key={task.id} value={task}>
                  <span className="grid min-w-0 pr-6">
                    <span className="truncate font-medium">{task.title}</span>
                    <span className="truncate text-muted-foreground">{describeTask(task)}</span>
                  </span>
                </ComboboxItem>
              )}
            </ComboboxList>
          </ComboboxContent>
        </Combobox>
        {error && <FieldError>No se pudieron buscar las tareas. {error}</FieldError>}
      </Field>
    </>
  );
}

function describeTask(task: RelatedTaskResponse) {
  return [
    task.identifier,
    task.projectName ?? "Sin proyecto",
    task.parentTaskTitle && `Subtarea de ${task.parentTaskTitle}`,
  ]
    .filter(Boolean)
    .join(" · ");
}
