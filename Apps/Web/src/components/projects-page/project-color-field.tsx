"use client";

import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import ProjectColorPicker from "./color-picker/project-color-picker";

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
    <Field>
      <FieldLabel htmlFor="project-color">Color</FieldLabel>
      <Popover>
        <PopoverTrigger
          id="project-color"
          disabled={disabled}
          render={<Button type="button" variant="outline" className="justify-start font-normal" />}
        >
          <span className="size-4 rounded-sm" style={{ backgroundColor: value }} />
          {value.toUpperCase()}
        </PopoverTrigger>
        {/* Sin esto, arrastrar dentro del selector también desliza y cierra el Drawer. */}
        <PopoverContent
          align="start"
          className="w-80 max-w-(--available-width) p-4"
          data-base-ui-swipe-ignore=""
        >
          <ProjectColorPicker value={value} onChange={onChange} />
        </PopoverContent>
      </Popover>
    </Field>
  );
}
