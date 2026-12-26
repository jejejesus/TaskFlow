import { ActivityEventType, type ActivityEventResponse } from "../api/activity";
import { TaskCurrentStatus } from "../api/tasks";
import { TeamRole } from "../api/teams";
import { statusLabels, teamRoleLabels } from "./constants";

const statusNames: Record<string, string> = {
  Todo: statusLabels[TaskCurrentStatus.Todo],
  InProgress: statusLabels[TaskCurrentStatus.InProgress],
  Done: statusLabels[TaskCurrentStatus.Done],
};

const roleNames: Record<string, string> = {
  Admin: teamRoleLabels[TeamRole.Admin],
  Member: teamRoleLabels[TeamRole.Member],
  Viewer: teamRoleLabels[TeamRole.Viewer],
};

const namesByType: Partial<Record<ActivityEventType, Record<string, string>>> = {
  [ActivityEventType.TaskStatusChanged]: statusNames,
  [ActivityEventType.MemberInvited]: roleNames,
  [ActivityEventType.MemberRoleChanged]: roleNames,
};

/**
 * La API termina algunos mensajes con el estatus o el rol en inglés. Solo se traduce esa última
 * palabra, para no alterar los títulos y nombres que escribió la persona.
 */
export function getActivityMessage({
  type,
  message,
}: Pick<ActivityEventResponse, "type" | "message">): string {
  const names = namesByType[type];
  if (!names) return message;
  return message.replace(/(\w+)\.$/, (ending, name: string) =>
    Object.hasOwn(names, name) ? `${names[name]}.` : ending,
  );
}
