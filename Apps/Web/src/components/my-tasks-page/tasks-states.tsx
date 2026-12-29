import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon } from "@hugeicons/core-free-icons";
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

export function TasksLoading() {
  return (
    <Empty className="flex-1 min-h-0">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <Spinner />
        </EmptyMedia>
        <EmptyTitle>Cargando tareas...</EmptyTitle>
      </EmptyHeader>
    </Empty>
  );
}

export function TasksError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <div className="flex flex-col items-start gap-2 pt-2">
      <Alert variant="destructive" className="max-w-md" role="alert">
        <AlertTitle>Error al cargar datos</AlertTitle>
        <AlertDescription>{message}</AlertDescription>
      </Alert>
      <Button variant="outline" onClick={onRetry}>
        Reintentar
      </Button>
    </div>
  );
}

/** Sin `onCreate`, la persona solo puede ver las tareas. */
export function TasksEmpty({
  inList,
  onShowAll,
  onCreate,
  onReload,
}: {
  /** Se eligió una lista, así que el proyecto puede tener otras tareas. */
  inList: boolean;
  /** Solo se piden las asignadas a la persona, así que puede haber otras. */
  onShowAll?: () => void;
  onCreate?: () => void;
  onReload: () => void;
}) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={TaskRemove02Icon} />
        </EmptyMedia>
        <EmptyTitle>{onShowAll ? "Sin tareas asignadas" : "Sin tareas"}</EmptyTitle>
        <EmptyDescription>
          {onShowAll
            ? "Cuando alguien te asigne una tarea, aparecerá aquí."
            : inList
              ? "No hay tareas en la lista elegida."
              : onCreate
                ? "Todavía no tienes ninguna tarea, inicia creando una nueva."
                : "Este proyecto todavía no tiene tareas."}
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent className="flex-row justify-center gap-2">
        {onCreate && <Button onClick={onCreate}>Crear tarea</Button>}
        {onShowAll && (
          <Button variant="outline" onClick={onShowAll}>
            Ver todas
          </Button>
        )}
        <Button variant="ghost" onClick={onReload}>
          Recargar
        </Button>
      </EmptyContent>
    </Empty>
  );
}

export function TasksNoResults({ onClear }: { onClear: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={TaskRemove02Icon} />
        </EmptyMedia>
        <EmptyTitle>Sin resultados</EmptyTitle>
        <EmptyDescription>Ninguna tarea coincide con la búsqueda o los filtros.</EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Button variant="outline" onClick={onClear}>
          Limpiar filtros
        </Button>
      </EmptyContent>
    </Empty>
  );
}
