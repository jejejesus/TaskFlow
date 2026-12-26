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

/** Valor de la opción que no filtra. */
export const ALL = "all";

export default function FilterSelect({
  id,
  label,
  options,
  value,
  onChange,
}: {
  id: string;
  label: string;
  /** `color` y `hint` acompañan a la etiqueta solo en la lista. */
  options: { value: string; label: string; color?: string; hint?: string }[];
  value: string;
  onChange: (value: string) => void;
}) {
  return (
    <Field className="w-full min-w-0 md:max-w-56">
      <FieldLabel htmlFor={id}>{label}</FieldLabel>
      <Select items={options} value={value} onValueChange={(next) => onChange(next ?? ALL)}>
        <SelectTrigger id={id} className="w-full">
          <SelectValue>
            {(selected: string) => (
              <span className="truncate">
                {options.find((option) => option.value === selected)?.label}
              </span>
            )}
          </SelectValue>
        </SelectTrigger>
        <SelectContent>
          <SelectGroup>
            {options.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                <span className="flex max-w-44 min-w-0 items-center gap-2">
                  {option.color && (
                    <span
                      className="size-2 shrink-0 rounded-full"
                      style={{ backgroundColor: option.color }}
                    />
                  )}
                  <span className="truncate">{option.label}</span>
                  {option.hint && (
                    <span className="shrink-100 truncate text-muted-foreground">{option.hint}</span>
                  )}
                </span>
              </SelectItem>
            ))}
          </SelectGroup>
        </SelectContent>
      </Select>
    </Field>
  );
}
