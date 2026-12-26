import { HugeiconsIcon } from "@hugeicons/react";
import { UserGroupIcon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

export default function TeamsEmpty({ onCreate }: { onCreate: () => void }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={UserGroupIcon} />
        </EmptyMedia>
        <EmptyTitle>Sin equipos</EmptyTitle>
        <EmptyDescription>
          Crea un equipo e invita a otras personas para compartir proyectos.
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Button onClick={onCreate}>Crear equipo</Button>
      </EmptyContent>
    </Empty>
  );
}
