"use client";

import { Field, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { AuditAction, type GetAuditLogsQuery } from "@/lib/api/audit";
import { auditActionLabels } from "@/lib/util/constants";
import AuditDateFilter from "./audit-date-filter";

const ALL = "all";

/** Estas acciones nunca aparecen en la auditoría de un equipo existente. */
const HIDDEN_ACTIONS = [AuditAction.TeamDeleted, AuditAction.NotificationPreferencesUpdated];

const actionOptions = [
  { value: ALL, label: "Todas" },
  ...Object.entries(auditActionLabels)
    .filter(([value]) => !HIDDEN_ACTIONS.includes(Number(value)))
    .map(([value, label]) => ({ value, label })),
];

export default function AuditFilters({
  query,
  people,
  onChange,
}: {
  query: GetAuditLogsQuery;
  /** Nombre de cada persona según su id. */
  people: Record<string, string>;
  onChange: (filters: Omit<GetAuditLogsQuery, "Page" | "PageSize">) => void;
}) {
  const peopleOptions = [
    { value: ALL, label: "Todas" },
    ...Object.entries(people).map(([value, label]) => ({ value, label })),
  ];

  return (
    <div className="flex flex-wrap gap-2">
      <FilterSelect
        id="audit-action"
        label="Acción"
        options={actionOptions}
        value={query.Action === undefined ? ALL : String(query.Action)}
        onChange={(value) => onChange({ Action: value === ALL ? undefined : Number(value) })}
      />
      <FilterSelect
        id="audit-person"
        label="Persona"
        options={peopleOptions}
        value={query.ActorUserId ?? ALL}
        onChange={(value) => onChange({ ActorUserId: value === ALL ? undefined : value })}
      />
      <AuditDateFilter from={query.From} to={query.To} onChange={onChange} />
    </div>
  );
}

function FilterSelect({
  id,
  label,
  options,
  value,
  onChange,
}: {
  id: string;
  label: string;
  options: { value: string; label: string }[];
  value: string;
  onChange: (value: string) => void;
}) {
  return (
    <Field className="w-full max-w-56">
      <FieldLabel htmlFor={id}>{label}</FieldLabel>
      <Select items={options} value={value} onValueChange={(next) => onChange(next ?? ALL)}>
        <SelectTrigger id={id} className="w-full">
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          <SelectGroup>
            {options.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                {option.label}
              </SelectItem>
            ))}
          </SelectGroup>
        </SelectContent>
      </Select>
    </Field>
  );
}
