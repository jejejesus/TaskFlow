import type { ReactNode } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowRight02Icon } from "@hugeicons/core-free-icons";
import CustomFieldValueText from "@/components/custom-field-value";
import LocalDateTime from "@/components/local-datetime";
import { AssigneeAvatar } from "@/components/task-assignees";
import { CustomFieldType } from "@/lib/api/custom-fields";
import {
  TaskField,
  type TaskFieldChangeResponse,
  type TaskHistoryEntryResponse,
} from "@/lib/api/history";
import { priorityLabels, taskFieldLabels } from "@/lib/util/constants";

/** Cómo se dice que el campo no tiene valor. */
const emptyLabels: Partial<Record<TaskField, string>> = {
  [TaskField.Description]: "Sin descripción",
  [TaskField.DueDate]: "Sin fecha límite",
  [TaskField.Project]: "Sin proyecto",
  [TaskField.List]: "Sin lista",
  [TaskField.ParentTask]: "Ninguna",
  [TaskField.Assignees]: "Sin asignar",
};

/** Las relaciones se agregan o se quitan; no pasan de un valor a otro. */
const relationFields = new Set([
  TaskField.WaitsFor,
  TaskField.Blocks,
  TaskField.RelatedTo,
  TaskField.DuplicateOf,
  TaskField.DuplicatedBy,
]);

export default function HistoryEntry({ entry }: { entry: TaskHistoryEntryResponse }) {
  return (
    <li className="flex min-w-0 gap-2 text-sm">
      <AssigneeAvatar assignee={{ name: entry.userName, profilePhotoUrl: entry.userPhotoUrl }} />
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <p className="flex min-w-0 flex-wrap items-baseline gap-x-2">
          <span className="min-w-0 font-medium wrap-anywhere">{entry.userName}</span>
          <span className="text-xs text-muted-foreground">
            <LocalDateTime value={entry.createdAt} withTime />
          </span>
        </p>
        <ul className="flex min-w-0 flex-col gap-1">
          {entry.changes.map((change, index) => (
            <li key={index} className="min-w-0 wrap-anywhere">
              <Change change={change} />
            </li>
          ))}
        </ul>
      </div>
    </li>
  );
}

function Change({ change }: { change: TaskFieldChangeResponse }) {
  const { field } = change;
  const label = change.customFieldName ?? taskFieldLabels[field] ?? "Otro dato";
  const type = change.customFieldType;
  const oldValue = (
    <Value field={field} type={type} value={change.oldValue} hidden={change.oldValueHidden} />
  );
  const newValue = (
    <Value field={field} type={type} value={change.newValue} hidden={change.newValueHidden} />
  );

  if (relationFields.has(field)) {
    const added = change.newValue !== null || change.newValueHidden;
    return (
      <>
        <Label>
          {added ? "Agregó" : "Quitó"} «{label}»:
        </Label>{" "}
        {added ? newValue : oldValue}
      </>
    );
  }

  if (field === TaskField.Description) {
    return (
      <details>
        <summary className="w-fit cursor-pointer text-muted-foreground hover:text-foreground">
          {label}: ver el cambio
        </summary>
        <dl className="mt-1 grid gap-2 rounded-lg border p-3 sm:grid-cols-2">
          <DescriptionValue label="Antes">{oldValue}</DescriptionValue>
          <DescriptionValue label="Después">{newValue}</DescriptionValue>
        </dl>
      </details>
    );
  }

  return (
    <>
      <Label>{label}:</Label> <span className="text-muted-foreground">{oldValue}</span>{" "}
      <HugeiconsIcon icon={ArrowRight02Icon} size={14} className="inline" aria-hidden />
      <span className="sr-only">cambió a</span> {newValue}
    </>
  );
}

function Label({ children }: { children: ReactNode }) {
  return <span className="text-muted-foreground">{children}</span>;
}

function DescriptionValue({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="whitespace-pre-line">{children}</dd>
    </div>
  );
}

function Value({
  field,
  type,
  value,
  hidden,
}: {
  field: TaskField;
  /** Tipo del campo personalizado. */
  type: CustomFieldType | null;
  value: string | null;
  hidden: boolean;
}) {
  if (hidden) return <em>De un equipo al que no perteneces</em>;
  if (type === CustomFieldType.Checkbox) return value === null ? "No" : "Sí";
  if (value === null) return emptyLabels[field] ?? "Sin valor";
  if (field === TaskField.CustomField) return <CustomFieldValueText type={type} value={value} />;
  if (field === TaskField.DueDate) return <LocalDateTime value={value} />;
  if (field === TaskField.Priority) return priorityLabels[Number(value)] ?? "Desconocida";
  return value;
}
