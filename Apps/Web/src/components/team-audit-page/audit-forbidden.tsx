import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { SquareLock02Icon } from "@hugeicons/core-free-icons";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

export default function AuditForbidden({ teamId }: { teamId: string }) {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={SquareLock02Icon} />
        </EmptyMedia>
        <EmptyTitle>Sin acceso a la auditoría</EmptyTitle>
        <EmptyDescription>
          Solo los administradores del equipo pueden consultar la auditoría.
        </EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link href={`/teams/${teamId}`} className={buttonVariants({ variant: "outline" })}>
          Volver al equipo
        </Link>
      </EmptyContent>
    </Empty>
  );
}
