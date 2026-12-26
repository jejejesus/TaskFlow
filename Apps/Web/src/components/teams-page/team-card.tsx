import Link from "next/link";
import {
  Card,
  CardAction,
  CardContent,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { TeamRole, type TeamResponse } from "@/lib/api/teams";
import TeamActions from "./team-actions";
import TeamMemberCount from "./team-member-count";
import TeamRoleBadge from "./team-role-badge";

export default function TeamCard({
  team,
  onEdit,
  onDeleted,
}: {
  team: TeamResponse;
  onEdit: (team: TeamResponse) => void;
  onDeleted: () => void;
}) {
  return (
    <Card className="h-full">
      <CardHeader>
        <CardTitle className="min-w-0 pt-1">
          <h2 className="wrap-anywhere">
            <Link className="hover:underline" href={`/teams/${team.id}`}>
              {team.name}
            </Link>
          </h2>
        </CardTitle>
        {team.currentUserRole === TeamRole.Admin && (
          <CardAction>
            <TeamActions team={team} onEdit={onEdit} onDeleted={onDeleted} />
          </CardAction>
        )}
      </CardHeader>
      <CardContent>
        <p className="line-clamp-3 wrap-anywhere text-muted-foreground">
          {team.description || "Sin descripción"}
        </p>
      </CardContent>
      <CardFooter className="mt-auto flex-wrap gap-2">
        <TeamRoleBadge role={team.currentUserRole} />
        <TeamMemberCount count={team.memberCount} />
      </CardFooter>
    </Card>
  );
}
