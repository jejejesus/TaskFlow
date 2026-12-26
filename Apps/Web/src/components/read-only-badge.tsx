import { HugeiconsIcon } from "@hugeicons/react";
import { SquareLock02Icon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";

export default function ReadOnlyBadge() {
  return (
    <Badge variant="outline" title="Tu rol en el equipo es Lector">
      <HugeiconsIcon icon={SquareLock02Icon} strokeWidth={2} />
      Solo lectura
    </Badge>
  );
}
