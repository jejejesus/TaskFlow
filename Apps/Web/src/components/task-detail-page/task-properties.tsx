import type { ReactNode } from "react";
import Link from "next/link";
import LocalDateTime from "@/components/local-datetime";
import TaskDueBadge from "@/components/task-due-badge";
import { Badge } from "@/components/ui/badge";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { taskBoardStatuses, type TaskCurrentStatus, type TaskResponse } from "@/lib/api/tasks";
import {
  DEFAULT_PROJECT_COLOR,
  priorityLabels,
  priorityStyles,
  statusLabels,
  statusStyles,
} from "@/lib/util/constants";

const statusOptions = taskBoardStatuses.map((status) => ({
  value: status,
  label: statusLabels[status],
}));

export default function TaskProperties({
  task,
  onStatusChange,
}: {
  task: TaskResponse;
  onStatusChange: (status: TaskCurrentStatus) => void;
}) {
  return (
    <dl className="grid h-fit gap-4 rounded-lg border p-4 text-sm sm:max-lg:grid-cols-2">
      <Property label="Estatus">
        {task.readOnly ? (
          <Badge className={statusStyles[task.status]}>{statusLabels[task.status]}</Badge>
        ) : (
          <Select
            items={statusOptions}
            value={task.status}
            onValueChange={(status) => status !== null && onStatusChange(status)}
          >
            <SelectTrigger aria-label="Estatus" className="w-full max-w-56">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectGroup>
                {statusOptions.map(({ value, label }) => (
                  <SelectItem key={value} value={value}>
                    {label}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        )}
      </Property>
      <Property label="Prioridad">
        <Badge className={priorityStyles[task.priority]}>{priorityLabels[task.priority]}</Badge>
      </Property>
      <Property label="Vencimiento">
        <LocalDateTime value={task.dueDate} />
        <TaskDueBadge task={task} />
      </Property>
      <Property label="Proyecto">
        {task.projectId ? (
          <Badge
            variant="outline"
            className="max-w-full"
            render={<Link href={`/projects/${task.projectId}`} />}
          >
            <span
              className="size-2 shrink-0 rounded-full"
              style={{ backgroundColor: task.projectColor ?? DEFAULT_PROJECT_COLOR }}
            />
            <span className="truncate">{task.projectName ?? "Proyecto"}</span>
          </Badge>
        ) : (
          "Sin proyecto"
        )}
      </Property>
      <Property label="Creada por">
        <span className="min-w-0 wrap-anywhere">{task.createdByName ?? "Usuario"}</span>
      </Property>
      <Property label="Creada el">
        <LocalDateTime value={task.createdAt} withTime />
      </Property>
      <Property label="Última edición">
        <LocalDateTime value={task.updatedAt} withTime />
      </Property>
    </dl>
  );
}

function Property({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd className="flex min-w-0 flex-wrap items-center gap-2">{children}</dd>
    </div>
  );
}
