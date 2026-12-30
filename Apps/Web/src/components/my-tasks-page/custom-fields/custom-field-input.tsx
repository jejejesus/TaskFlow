import DatePicker from "@/components/date-picker";
import { Checkbox } from "@/components/ui/checkbox";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { AssignableMember } from "@/lib/api/assignees";
import {
  CustomFieldType,
  FIELD_LINK_MAX_LENGTH,
  FIELD_TEXT_MAX_LENGTH,
  type CustomFieldResponse,
} from "@/lib/api/custom-fields";
import { parseDateOnly, toDateOnly, type FieldDraft } from "@/lib/util/custom-fields";

const EMPTY = "none";

export function getFieldInputId(field: CustomFieldResponse) {
  return `custom-field-${field.id}`;
}

/** Control para capturar un campo personalizado, según su tipo. */
export default function CustomFieldInput({
  field,
  draft,
  onDraftChange,
  people,
  error,
  disabled,
}: {
  field: CustomFieldResponse;
  draft: FieldDraft;
  onDraftChange: (draft: FieldDraft) => void;
  /** A quiénes se puede elegir; null mientras cargan. */
  people: AssignableMember[] | null;
  error: string | undefined;
  disabled: boolean;
}) {
  const id = getFieldInputId(field);
  const errorId = `${id}-error`;
  const control = {
    id,
    disabled,
    "aria-invalid": error ? true : undefined,
    "aria-describedby": error ? errorId : undefined,
  };

  if (typeof draft === "boolean") {
    return (
      <Field orientation="horizontal">
        <Checkbox id={id} checked={draft} onCheckedChange={onDraftChange} disabled={disabled} />
        <FieldLabel htmlFor={id} className="wrap-anywhere">
          {field.name}
        </FieldLabel>
      </Field>
    );
  }

  return (
    <Field data-invalid={error ? true : undefined}>
      <FieldLabel htmlFor={id} className="wrap-anywhere">
        <span>
          {field.name} {field.isRequired && <span className="text-destructive">*</span>}
        </span>
      </FieldLabel>
      {field.type === CustomFieldType.Date ? (
        <DatePicker
          {...control}
          value={draft ? parseDateOnly(draft) : undefined}
          onValueChange={(date) => onDraftChange(date ? toDateOnly(date) : "")}
          emptyLabel="Sin fecha"
          clearLabel={`Quitar ${field.name}`}
        />
      ) : field.type === CustomFieldType.List || field.type === CustomFieldType.Person ? (
        <ChoiceSelect
          {...control}
          value={draft}
          onValueChange={onDraftChange}
          options={
            field.type === CustomFieldType.List
              ? field.options.map((option) => ({ value: option.id, label: option.name }))
              : (people?.map((person) => ({ value: person.userId, label: person.name })) ?? null)
          }
        />
      ) : (
        <Input
          {...control}
          value={draft}
          onChange={(event) => onDraftChange(event.target.value)}
          required={field.isRequired}
          {...(field.type === CustomFieldType.Number
            ? { inputMode: "decimal", autoComplete: "off" }
            : field.type === CustomFieldType.Link
              ? {
                  inputMode: "url",
                  placeholder: "https://",
                  autoComplete: "off",
                  maxLength: FIELD_LINK_MAX_LENGTH,
                }
              : { maxLength: FIELD_TEXT_MAX_LENGTH })}
        />
      )}
      {error && <FieldError id={errorId}>{error}</FieldError>}
    </Field>
  );
}

function ChoiceSelect({
  options,
  value,
  onValueChange,
  disabled,
  ...trigger
}: {
  id: string;
  /** null mientras cargan. */
  options: { value: string; label: string }[] | null;
  value: string;
  onValueChange: (value: string) => void;
  disabled: boolean;
  "aria-invalid"?: boolean;
  "aria-describedby"?: string;
}) {
  const items = [
    { value: EMPTY, label: options ? "Sin elegir" : "Cargando..." },
    ...(options ?? []),
  ];

  return (
    <Select
      items={items}
      value={options?.some((option) => option.value === value) ? value : EMPTY}
      onValueChange={(next) => onValueChange(!next || next === EMPTY ? "" : next)}
      disabled={disabled || !options}
    >
      <SelectTrigger {...trigger} className="w-full">
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        <SelectGroup>
          {items.map((option) => (
            <SelectItem key={option.value} value={option.value}>
              <span className="pr-6 wrap-anywhere whitespace-normal">{option.label}</span>
            </SelectItem>
          ))}
        </SelectGroup>
      </SelectContent>
    </Select>
  );
}
