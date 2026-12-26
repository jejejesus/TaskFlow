import { HugeiconsIcon } from "@hugeicons/react";
import { Activity01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

/** `onClear` solo se indica si hay filtros activos. */
export default function ActivityEmpty({ onClear }: { onClear?: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={Activity01Icon} />
        </EmptyMedia>
        <EmptyTitle>{onClear ? "Sin resultados" : "Sin actividad"}</EmptyTitle>
        <EmptyDescription>
          {onClear
            ? "Ningún evento coincide con los filtros."
            : "Aquí aparecerán los cambios en tus tareas, proyectos y equipos."}
        </EmptyDescription>
      </EmptyHeader>
      {onClear && (
        <EmptyContent>
          <Button variant="outline" onClick={onClear}>
            Limpiar filtros
          </Button>
        </EmptyContent>
      )}
    </Empty>
  );
}
