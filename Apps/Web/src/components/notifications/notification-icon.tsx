import { HugeiconsIcon } from "@hugeicons/react";
import {
  AtSignIcon,
  InformationCircleIcon,
  Mail01Icon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { NotificationType } from "@/lib/api/notifications";

const notificationStyles: Record<NotificationType, string> = {
  [NotificationType.Mention]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [NotificationType.TeamInvitation]: "bg-blue-500/10 text-blue-700 dark:text-blue-400",
  [NotificationType.TeamActivity]: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  [NotificationType.System]: "bg-muted text-muted-foreground",
};

export function NotificationIcon({
  type,
  className = "",
}: {
  type: NotificationType;
  className?: string;
}) {
  const icon =
    type === NotificationType.Mention
      ? AtSignIcon
      : type === NotificationType.TeamInvitation
        ? Mail01Icon
        : type === NotificationType.TeamActivity
          ? UserGroupIcon
          : InformationCircleIcon;

  return (
    <span
      className={`flex size-8 shrink-0 items-center justify-center rounded-lg ${notificationStyles[type] ?? notificationStyles[NotificationType.System]} ${className}`}
    >
      <HugeiconsIcon icon={icon} size={16} strokeWidth={2} aria-hidden="true" />
    </span>
  );
}
