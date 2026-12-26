import { Badge } from "@/components/ui/badge";
import { TeamRole } from "@/lib/api/teams";
import { teamRoleLabels } from "@/lib/util/constants";

export default function TeamRoleBadge({ role }: { role: TeamRole }) {
  return (
    <Badge variant={role === TeamRole.Admin ? "secondary" : "outline"}>
      {teamRoleLabels[role]}
    </Badge>
  );
}
