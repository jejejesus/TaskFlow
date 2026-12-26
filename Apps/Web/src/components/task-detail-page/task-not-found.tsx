import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { TaskRemove02Icon } from "@hugeicons/core-free-icons";
import { buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";

export default function TaskNotFound() {
  return (
    <Empty>
      <EmptyHeader>
        <EmptyMedia variant="icon">
          <HugeiconsIcon icon={TaskRemove02Icon} />
        </EmptyMedia>
        <EmptyTitle>Tarea no disponible</EmptyTitle>
        <EmptyDescription>La tarea no existe o no tienes acceso a ella.</EmptyDescription>
      </EmptyHeader>
      <EmptyContent>
        <Link href="/my-tasks" className={buttonVariants({ variant: "outline" })}>
          Ver mis tareas
        </Link>
      </EmptyContent>
    </Empty>
  );
}
