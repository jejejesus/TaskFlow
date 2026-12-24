"use client";

import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { projectColors } from "@/lib/util/constants";

export default function ProjectColorField({
  value,
  onChange,
  disabled,
}: {
  value: string;
  onChange: (color: string) => void;
  disabled: boolean;
}) {
  return (
    <fieldset disabled={disabled} className="flex flex-col gap-2 disabled:opacity-50">
      <legend className="mb-2 font-medium">Color</legend>
      <div className="flex flex-wrap gap-2">
        {projectColors.map((color) => (
          <label key={color.value} title={color.label} className="relative size-6">
            <input
              type="radio"
              name="project-color"
              value={color.value}
              checked={value.toUpperCase() === color.value}
              onChange={() => onChange(color.value)}
              aria-label={color.label}
              className="size-6 cursor-pointer appearance-none rounded-md ring-offset-2 ring-offset-popover outline-none checked:ring-2 checked:ring-foreground focus-visible:ring-2 focus-visible:ring-ring"
              style={{ backgroundColor: color.value }}
            />
          </label>
        ))}
      </div>
      <Field orientation="horizontal" className="w-auto">
        <Input
          id="project-custom-color"
          type="color"
          value={value}
          onChange={(event) => onChange(event.target.value)}
          className="w-12 shrink-0 cursor-pointer p-1"
        />
        <FieldLabel htmlFor="project-custom-color">Personalizado</FieldLabel>
      </Field>
    </fieldset>
  );
}
