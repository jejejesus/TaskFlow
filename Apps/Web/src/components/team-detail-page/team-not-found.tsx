import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserGroupIcon } from "@hugeicons/core-free-icons";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

export default function TeamNotFound() {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={UserGroupIcon} />
        </EmptyMedia>
        <EmptyTitle>Equipo no disponible</EmptyTitle>
        <EmptyDescription>El equipo no existe o no tienes acceso a él.</EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link href="/teams" className={buttonVariants({ variant: "outline" })}>
          Ver mis equipos
        </Link>
      </EmptyContent>
    </Empty>
  );
}
