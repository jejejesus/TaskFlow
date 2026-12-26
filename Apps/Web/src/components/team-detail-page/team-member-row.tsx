import LocalDateTime from "@/components/local-datetime";
import TeamRoleBadge from "@/components/teams-page/team-role-badge";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Badge } from "@/components/ui/badge";
import { TableCell, TableRow } from "@/components/ui/table";
import type { TeamMemberResponse } from "@/lib/api/teams";
import MemberRoleField from "./member-role-field";
import RemoveMemberButton from "./remove-member-button";

export default function TeamMemberRow({
  teamId,
  member,
  isOwner,
  isCurrentUser,
  canManage,
  onRoleChanged,
  onRemoved,
}: {
  teamId: string;
  member: TeamMemberResponse;
  isOwner: boolean;
  isCurrentUser: boolean;
  canManage: boolean;
  onRoleChanged: () => void;
  onRemoved: () => void;
}) {
  const name = member.fullName?.trim() || member.email;
  // La API no permite cambiar el rol del propietario ni quitarlo del equipo.
  const editable = canManage && !isOwner;

  return (
    <TableRow>
      <TableCell>
        <div className="flex items-center gap-2">
          <Avatar>
            {member.profilePhotoUrl && <AvatarImage src={member.profilePhotoUrl} alt="" />}
            <AvatarFallback>{Array.from(name)[0]?.toUpperCase()}</AvatarFallback>
          </Avatar>
          <div className="grid">
            <span className="flex items-center gap-1.5 font-medium">
              {name}
              {isCurrentUser && <span className="font-normal text-muted-foreground">(tú)</span>}
              {isOwner && <Badge variant="outline">Propietario</Badge>}
            </span>
            {name !== member.email && <span className="text-muted-foreground">{member.email}</span>}
          </div>
        </div>
      </TableCell>
      <TableCell>
        {editable ? (
          <MemberRoleField
            teamId={teamId}
            member={member}
            name={name}
            isCurrentUser={isCurrentUser}
            onChanged={onRoleChanged}
          />
        ) : (
          <TeamRoleBadge role={member.role} />
        )}
      </TableCell>
      <TableCell className="text-muted-foreground">
        <LocalDateTime value={member.joinedAt} />
      </TableCell>
      {canManage && (
        <TableCell className="text-right">
          {editable && (
            <RemoveMemberButton
              teamId={teamId}
              userId={member.userId}
              name={name}
              isCurrentUser={isCurrentUser}
              onRemoved={onRemoved}
            />
          )}
        </TableCell>
      )}
    </TableRow>
  );
}
