import {
  Avatar,
  AvatarFallback,
  AvatarGroup,
  AvatarGroupCount,
  AvatarImage,
} from "@/components/ui/avatar";
import type { TaskAssigneeResponse } from "@/lib/api/tasks";
import { getInitials } from "@/lib/util/initials";

const MAX_AVATARS = 3;

export function AssigneeAvatar({
  assignee,
}: {
  assignee: Pick<TaskAssigneeResponse, "name" | "profilePhotoUrl">;
}) {
  return (
    <Avatar size="sm">
      {assignee.profilePhotoUrl && <AvatarImage src={assignee.profilePhotoUrl} alt="" />}
      <AvatarFallback>{getInitials(assignee.name)}</AvatarFallback>
    </Avatar>
  );
}

/** Fotos o iniciales de los responsables o, con otro `label`, de otras personas de la tarea. */
export default function TaskAssignees({
  assignees,
  label = "Responsables",
}: {
  assignees: TaskAssigneeResponse[];
  label?: string;
}) {
  if (assignees.length === 0) return null;

  const names = assignees.map((assignee) => assignee.name).join(", ");
  // "+1" ocuparía lo mismo que la foto que falta.
  const shown = assignees.length > MAX_AVATARS + 1 ? assignees.slice(0, MAX_AVATARS) : assignees;
  const hidden = assignees.length - shown.length;

  return (
    <AvatarGroup className="-space-x-1" role="img" aria-label={`${label}: ${names}`} title={names}>
      {shown.map((assignee) => (
        <AssigneeAvatar key={assignee.userId} assignee={assignee} />
      ))}
      {hidden > 0 && <AvatarGroupCount>+{hidden}</AvatarGroupCount>}
    </AvatarGroup>
  );
}
