import { HugeiconsIcon } from "@hugeicons/react";
import { Audit01Icon } from "@hugeicons/core-free-icons";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";

export function AuditLoading() {
  return (
    <Empty className="min-h-0 flex-1">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <Spinner />
        </EmptyMedia>
        <EmptyTitle>Cargando registros...</EmptyTitle>
      </EmptyHeader>
    </Empty>
  );
}

export function AuditError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <div className="flex flex-col items-start gap-2">
      <Alert variant="destructive" className="max-w-md" role="alert">
        <AlertTitle>Error al cargar la auditoría</AlertTitle>
        <AlertDescription>{message}</AlertDescription>
      </Alert>
      <Button variant="outline" onClick={onRetry}>
        Reintentar
      </Button>
    </div>
  );
}

/** `onClear` solo se indica si hay filtros activos. */
export function AuditEmpty({ onClear }: { onClear?: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={Audit01Icon} />
        </EmptyMedia>
        <EmptyTitle>{onClear ? "Sin resultados" : "Sin registros"}</EmptyTitle>
        <EmptyDescription>
          {onClear
            ? "Ningún registro coincide con los filtros."
            : "Los cambios del equipo aparecerán aquí."}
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
