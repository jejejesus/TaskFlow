import { HugeiconsIcon } from "@hugeicons/react";
import { UserMultipleIcon } from "@hugeicons/core-free-icons";
import { Badge } from "@/components/ui/badge";

export default function TeamMemberCount({ count }: { count: number }) {
  return (
    <Badge variant="outline">
      <HugeiconsIcon icon={UserMultipleIcon} strokeWidth={2} />
      {count === 1 ? "1 integrante" : `${count} integrantes`}
    </Badge>
  );
}
