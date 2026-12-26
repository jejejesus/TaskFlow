import { HugeiconsIcon } from "@hugeicons/react";
import { FolderRemoveIcon, FolderSearchIcon } from "@hugeicons/core-free-icons";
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

export function ProjectsLoading({ label = "Cargando proyectos..." }: { label?: string }) {
  return (
    <Empty className="min-h-0 flex-1">
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <Spinner />
        </EmptyMedia>
        <EmptyTitle>{label}</EmptyTitle>
      </EmptyHeader>
    </Empty>
  );
}

/** Sin `onCreate`, la persona solo puede ver los proyectos. */
export function ProjectsEmpty({
  teamName,
  onCreate,
}: {
  teamName?: string;
  onCreate?: () => void;
}) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={FolderRemoveIcon} />
        </EmptyMedia>
        <EmptyTitle>Sin proyectos</EmptyTitle>
        <EmptyDescription>
          {teamName
            ? `${teamName} todavía no tiene proyectos.`
            : "Todavía no tienes ningún proyecto personal, inicia creando uno nuevo."}
        </EmptyDescription>
      </EmptyHeader>
      {onCreate && (
        <EmptyContent>
          <Button onClick={onCreate}>Crear proyecto</Button>
        </EmptyContent>
      )}
    </Empty>
  );
}

export function ProjectsNoResults({ onClear }: { onClear: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={FolderSearchIcon} />
        </EmptyMedia>
        <EmptyTitle>Sin resultados</EmptyTitle>
        <EmptyDescription>Ningún proyecto coincide con la búsqueda.</EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Button variant="outline" onClick={onClear}>
          Limpiar búsqueda
        </Button>
      </EmptyContent>
    </Empty>
  );
}
