import { HugeiconsIcon } from "@hugeicons/react";
import {
  AtSignIcon,
  ChartGanttIcon,
  Mail01Icon,
  TaskDaily01Icon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { ActivityEventType } from "@/lib/api/activity";

export function activityIcon(type: ActivityEventType) {
  if (
    type === ActivityEventType.TeamCreated ||
    type === ActivityEventType.TeamUpdated ||
    type === ActivityEventType.TeamDeleted ||
    type === ActivityEventType.MemberInvited ||
    type === ActivityEventType.MemberJoined ||
    type === ActivityEventType.MemberRemoved ||
    type === ActivityEventType.MemberRoleChanged
  ) {
    return UserGroupIcon;
  }

  if (
    type === ActivityEventType.InvitationAccepted ||
    type === ActivityEventType.InvitationRejected ||
    type === ActivityEventType.InvitationRevoked
  ) {
    return Mail01Icon;
  }

  if (
    type === ActivityEventType.ProjectCreated ||
    type === ActivityEventType.ProjectUpdated ||
    type === ActivityEventType.ProjectDeleted
  ) {
    return ChartGanttIcon;
  }

  if (type === ActivityEventType.MentionCreated) return AtSignIcon;

  return TaskDaily01Icon;
}

export function activityIconStyle(type: ActivityEventType): string {
  if (type === ActivityEventType.MentionCreated) {
    return "bg-amber-500/10 text-amber-700 dark:text-amber-400";
  }
  if (
    type === ActivityEventType.TeamCreated ||
    type === ActivityEventType.TeamUpdated ||
    type === ActivityEventType.TeamDeleted ||
    type === ActivityEventType.MemberInvited ||
    type === ActivityEventType.MemberJoined ||
    type === ActivityEventType.MemberRemoved ||
    type === ActivityEventType.MemberRoleChanged
  ) {
    return "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400";
  }
  if (
    type === ActivityEventType.ProjectCreated ||
    type === ActivityEventType.ProjectUpdated ||
    type === ActivityEventType.ProjectDeleted
  ) {
    return "bg-blue-500/10 text-blue-700 dark:text-blue-400";
  }
  return "bg-muted text-muted-foreground";
}

export function ActivityIcon({ type }: { type: ActivityEventType }) {
  return (
    <span
      className={`flex size-8 shrink-0 items-center justify-center rounded-lg ${activityIconStyle(type)}`}
    >
      <HugeiconsIcon icon={activityIcon(type)} size={16} strokeWidth={2} aria-hidden="true" />
    </span>
  );
}
