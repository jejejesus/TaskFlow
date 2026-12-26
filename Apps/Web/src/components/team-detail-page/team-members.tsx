import { Table, TableBody, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { TeamRole, type TeamMemberResponse, type TeamResponse } from "@/lib/api/teams";
import { stackedTable } from "@/lib/util/stacked-table";
import TeamMemberRow from "./team-member-row";

export default function TeamMembers({
  team,
  members,
  currentUserId,
  onChanged,
  onLeft,
}: {
  team: TeamResponse;
  members: TeamMemberResponse[];
  currentUserId: string;
  onChanged: () => void;
  /** La persona se quitó a sí misma y ya no puede ver el equipo. */
  onLeft: () => void;
}) {
  const canManage = team.currentUserRole === TeamRole.Admin;

  return (
    <section aria-labelledby="team-members-title" className="flex flex-col gap-2">
      <h2 id="team-members-title" className="text-lg font-semibold">
        Integrantes
      </h2>
      <Table className={stackedTable.table}>
        <TableHeader className={stackedTable.header}>
          <TableRow>
            <TableHead>Integrante</TableHead>
            <TableHead>Rol</TableHead>
            <TableHead>Se unió</TableHead>
            {canManage && (
              <TableHead>
                <span className="sr-only">Acciones</span>
              </TableHead>
            )}
          </TableRow>
        </TableHeader>
        <TableBody className={stackedTable.body}>
          {members.map((member) => {
            const isCurrentUser = member.userId === currentUserId;
            return (
              <TeamMemberRow
                key={member.userId}
                teamId={team.id}
                member={member}
                isOwner={member.userId === team.ownerId}
                isCurrentUser={isCurrentUser}
                canManage={canManage}
                onRoleChanged={onChanged}
                onRemoved={isCurrentUser ? onLeft : onChanged}
              />
            );
          })}
        </TableBody>
      </Table>
    </section>
  );
}
