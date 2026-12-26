import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { useProjectAssignees } from "@/hooks/use-project-assignees";
import { ASSIGNED_TO_ME, UNASSIGNED } from "@/lib/api/tasks";

const ALL_VALUE = "all";

export default function AssigneeFilter({
  projectId,
  reloadKey,
  value,
  onValueChange,
}: {
  /** Con un proyecto de equipo, también se puede elegir a cada integrante. */
  projectId: string | undefined;
  reloadKey: number;
  value: string | undefined;
  onValueChange: (assignee: string | undefined) => void;
}) {
  const { data, error } = useProjectAssignees(projectId, reloadKey);

  const options = [
    { value: ALL_VALUE, label: "Todos" },
    { value: ASSIGNED_TO_ME, label: "Yo" },
    { value: UNASSIGNED, label: "Sin asignar" },
    ...(data?.members ?? [])
      .filter((member) => member.userId !== data?.currentUserId)
      .map((member) => ({ value: member.userId, label: member.name })),
  ];

  return (
    <Field className="w-full min-w-0 max-md:col-span-2 md:max-w-48">
      <FieldLabel htmlFor="assignee-filter">Responsable</FieldLabel>
      <Select
        value={value ?? ALL_VALUE}
        onValueChange={(next) => onValueChange(!next || next === ALL_VALUE ? undefined : next)}
      >
        <SelectTrigger id="assignee-filter" className="w-full">
          <SelectValue>
            {(selected: string) => (
              <span className="truncate">
                {options.find((option) => option.value === selected)?.label ??
                  "Persona no disponible"}
              </span>
            )}
          </SelectValue>
        </SelectTrigger>
        <SelectContent alignItemWithTrigger={false} align="start" className="w-auto max-w-72">
          <SelectGroup>
            {options.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                <span className="truncate">{option.label}</span>
              </SelectItem>
            ))}
          </SelectGroup>
        </SelectContent>
      </Select>
      {error && <FieldError>No se pudieron cargar los integrantes. {error}</FieldError>}
    </Field>
  );
}
