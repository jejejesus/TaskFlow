import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { FolderRemoveIcon } from "@hugeicons/core-free-icons";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

export default function ProjectNotFound() {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={FolderRemoveIcon} />
        </EmptyMedia>
        <EmptyTitle>Proyecto no disponible</EmptyTitle>
        <EmptyDescription>El proyecto no existe o no tienes acceso a él.</EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link href="/projects" className={buttonVariants({ variant: "outline" })}>
          Ver mis proyectos
        </Link>
      </EmptyContent>
    </Empty>
  );
}
