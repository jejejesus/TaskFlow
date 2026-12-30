import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

/** `onClear` solo se indica si hay una búsqueda. */
export default function TrashEmpty({ onClear }: { onClear?: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={Delete02Icon} />
        </EmptyMedia>
        <EmptyTitle>{onClear ? "Sin resultados" : "La papelera está vacía"}</EmptyTitle>
        <EmptyDescription>
          {onClear
            ? "Ninguna tarea eliminada coincide con la búsqueda."
            : "Aquí aparecerán las tareas que elimines tú o tu equipo."}
        </EmptyDescription>
      </EmptyHeader>
      {onClear && (
        <EmptyContent>
          <Button variant="outline" onClick={onClear}>
            Limpiar búsqueda
          </Button>
        </EmptyContent>
      )}
    </Empty>
  );
}
