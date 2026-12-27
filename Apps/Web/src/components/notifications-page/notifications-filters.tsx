"use client";

import FilterSelect, { ALL } from "@/components/filter-select";
import { NotificationType, type GetNotificationsQuery } from "@/lib/api/notifications";
import { notificationTypeLabels } from "@/lib/util/constants";

/** La API todavía no crea notificaciones de los demás tipos. */
const typeOptions = [
  { value: ALL, label: "Todos" },
  ...[
    NotificationType.TaskAssigned,
    NotificationType.TaskComment,
    NotificationType.Mention,
    NotificationType.TaskDue,
    NotificationType.TeamInvitation,
  ].map((type) => ({
    value: String(type),
    label: notificationTypeLabels[type],
  })),
];

const readOptions = [
  { value: ALL, label: "Todas" },
  { value: "false", label: "No leídas" },
  { value: "true", label: "Leídas" },
];

export default function NotificationsFilters({
  query,
  onChange,
}: {
  query: GetNotificationsQuery;
  onChange: (filters: Pick<GetNotificationsQuery, "Type" | "IsRead">) => void;
}) {
  return (
    <div className="grid min-w-0 flex-1 grid-cols-2 gap-2 max-md:basis-full md:flex md:flex-wrap">
      <FilterSelect
        id="notifications-type"
        label="Tipo"
        options={typeOptions}
        value={query.Type === undefined ? ALL : String(query.Type)}
        onChange={(value) => onChange({ Type: value === ALL ? undefined : Number(value) })}
      />
      <FilterSelect
        id="notifications-read"
        label="Estado"
        options={readOptions}
        value={query.IsRead === undefined ? ALL : String(query.IsRead)}
        onChange={(value) => onChange({ IsRead: value === ALL ? undefined : value === "true" })}
      />
    </div>
  );
}
