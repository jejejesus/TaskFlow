"use client";

import { es } from "react-day-picker/locale";
import { HugeiconsIcon } from "@hugeicons/react";
import { Calendar03Icon, Cancel01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { ButtonGroup } from "@/components/ui/button-group";
import { Calendar } from "@/components/ui/calendar";
import { Field, FieldLabel } from "@/components/ui/field";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";

const dateFormat = new Intl.DateTimeFormat("es-MX", {
  day: "numeric",
  month: "short",
  year: "numeric",
});

function endOfDay(date: Date) {
  const end = new Date(date);
  end.setHours(23, 59, 59, 999);
  return end;
}

/** Rango de días completos, en la zona horaria de la persona. */
export default function AuditDateFilter({
  from,
  to,
  onChange,
}: {
  from?: string;
  to?: string;
  onChange: (range: { From?: string; To?: string }) => void;
}) {
  const start = from ? new Date(from) : undefined;
  const end = to ? new Date(to) : undefined;

  return (
    <Field className="w-full max-md:col-span-2 md:max-w-72">
      <FieldLabel htmlFor="audit-dates">Fechas</FieldLabel>
      <ButtonGroup>
        <Popover>
          <PopoverTrigger
            id="audit-dates"
            render={<Button variant="outline" className="flex-1 justify-start font-normal" />}
          >
            <HugeiconsIcon icon={Calendar03Icon} strokeWidth={2} />
            {start && end ? dateFormat.formatRange(start, end) : "Cualquier fecha"}
          </PopoverTrigger>
          <PopoverContent align="start" className="w-auto p-0">
            <Calendar
              mode="range"
              locale={es}
              selected={{ from: start, to: end }}
              defaultMonth={start}
              onSelect={(range) =>
                onChange({
                  From: range?.from?.toISOString(),
                  To: range?.from && endOfDay(range.to ?? range.from).toISOString(),
                })
              }
            />
          </PopoverContent>
        </Popover>
        {start && (
          <Button
            variant="outline"
            size="icon"
            aria-label="Quitar fechas"
            onClick={() => onChange({ From: undefined, To: undefined })}
          >
            <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
          </Button>
        )}
      </ButtonGroup>
    </Field>
  );
}
