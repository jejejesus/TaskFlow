import { useEffect, useState } from "react";
import { searchDependencyCandidates } from "@/actions/dependencies-actions";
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
import {
  DEPENDENCY_SEARCH_MAX_LENGTH,
  dependencyTypeLabels,
  TaskDependencyType,
  type RelatedTaskResponse,
} from "@/lib/api/dependencies";

/** Sentido de la dependencia y la otra tarea, que se busca en la API. */
export default function DependencyFields({
  taskId,
  type,
  onTypeChange,
  value,
  onValueChange,
}: {
  taskId: string;
  type: TaskDependencyType;
  onTypeChange: (type: TaskDependencyType) => void;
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
        void searchDependencyCandidates(taskId, search)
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
  }, [taskId, search]);

  return (
    <>
      <Field>
        <FieldLabel htmlFor="dependency-type">Esta tarea</FieldLabel>
        <Select
          value={String(type)}
          onValueChange={(next) => {
            if (next) onTypeChange(Number(next));
          }}
        >
          <SelectTrigger id="dependency-type" className="w-full">
            <SelectValue>
              {(selected: string) => dependencyTypeLabels[Number(selected) as TaskDependencyType]}
            </SelectValue>
          </SelectTrigger>
          <SelectContent>
            <SelectGroup>
              {[TaskDependencyType.WaitsFor, TaskDependencyType.Blocks].map((option) => (
                <SelectItem key={option} value={String(option)}>
                  {dependencyTypeLabels[option]}
                </SelectItem>
              ))}
            </SelectGroup>
          </SelectContent>
        </Select>
      </Field>
      <Field>
        <FieldLabel htmlFor="dependency-task">Tarea</FieldLabel>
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
            id="dependency-task"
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
