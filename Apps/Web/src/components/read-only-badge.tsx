import { HugeiconsIcon } from "@hugeicons/react";
import { SquareLock02Icon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";
import { isInactive, type ProjectLifecycleStatus } from "@/lib/api/projects";
import { projectStatusLabels } from "@/lib/util/constants";

/** Con el estado del proyecto, dice si es por él o por el rol de la persona. */
export default function ReadOnlyBadge({
  projectStatus = null,
}: {
  projectStatus?: ProjectLifecycleStatus | null;
}) {
  const status =
    projectStatus !== null && isInactive(projectStatus)
      ? projectStatusLabels[projectStatus].toLowerCase()
      : null;

  return (
    <Badge
      variant="outline"
      title={
        status ? `El proyecto está ${status} y es de solo lectura` : "Tu rol en el equipo es Lector"
      }
    >
      <HugeiconsIcon icon={SquareLock02Icon} strokeWidth={2} />
      {status ? `Proyecto ${status}` : "Solo lectura"}
    </Badge>
  );
}
