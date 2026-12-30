"use client";

import { useState } from "react";
import { es } from "react-day-picker/locale";
import { HugeiconsIcon } from "@hugeicons/react";
import { Calendar03Icon, Cancel01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { ButtonGroup } from "@/components/ui/button-group";
import { Calendar } from "@/components/ui/calendar";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";

const dateFormat = new Intl.DateTimeFormat("es-MX", {
  day: "numeric",
  month: "long",
  year: "numeric",
});

/** Elige un día en un calendario, y permite quitarlo. */
export default function DatePicker({
  id,
  value,
  onValueChange,
  emptyLabel,
  clearLabel,
  disabled,
  "aria-invalid": invalid,
  "aria-describedby": describedBy,
}: {
  id: string;
  value: Date | undefined;
  onValueChange: (date: Date | undefined) => void;
  emptyLabel: string;
  /** Nombre del botón que quita la fecha. */
  clearLabel: string;
  disabled: boolean;
  "aria-invalid"?: boolean;
  "aria-describedby"?: string;
}) {
  const [open, setOpen] = useState(false);

  return (
    <ButtonGroup>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger
          id={id}
          disabled={disabled}
          aria-invalid={invalid}
          aria-describedby={describedBy}
          render={
            <Button type="button" variant="outline" className="flex-1 justify-start font-normal" />
          }
        >
          <HugeiconsIcon icon={Calendar03Icon} strokeWidth={2} />
          {value ? dateFormat.format(value) : emptyLabel}
        </PopoverTrigger>
        <PopoverContent align="start" className="w-auto p-0">
          <Calendar
            mode="single"
            locale={es}
            selected={value}
            defaultMonth={value}
            onSelect={(date) => {
              onValueChange(date);
              setOpen(false);
            }}
          />
        </PopoverContent>
      </Popover>
      {value && (
        <Button
          type="button"
          variant="outline"
          size="icon"
          aria-label={clearLabel}
          onClick={() => onValueChange(undefined)}
          disabled={disabled}
        >
          <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
        </Button>
      )}
    </ButtonGroup>
  );
}
