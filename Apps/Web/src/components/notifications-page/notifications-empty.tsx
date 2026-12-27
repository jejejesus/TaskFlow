import { HugeiconsIcon } from "@hugeicons/react";
import { NotificationOff01Icon } from "@hugeicons/core-free-icons";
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
export default function NotificationsEmpty({ onClear }: { onClear?: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={NotificationOff01Icon} />
        </EmptyMedia>
        <EmptyTitle>{onClear ? "Sin resultados" : "Sin notificaciones"}</EmptyTitle>
        <EmptyDescription>
          {onClear
            ? "Ninguna notificación coincide con los filtros."
            : "Aquí aparecerán tus invitaciones a equipos y las menciones en tareas y comentarios."}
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
