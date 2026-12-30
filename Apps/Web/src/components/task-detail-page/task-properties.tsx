import { useRef, useState, type ReactNode } from "react";
import Link from "next/link";
import CustomFieldValueText from "@/components/custom-field-value";
import LocalDateTime from "@/components/local-datetime";
import StatusWarningPopover from "@/components/my-tasks-page/status-warning-popover";
import { StatusLabel, TaskStatusBadge } from "@/components/status-label";
import { AssigneeAvatar } from "@/components/task-assignees";
import TaskBlockedBadge from "@/components/task-blocked-badge";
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
import { CustomFieldType, type CustomFieldResponse } from "@/lib/api/custom-fields";
import { getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import { DEFAULT_PROJECT_COLOR, priorityLabels, priorityStyles } from "@/lib/util/constants";
import { getStatusWarning } from "@/lib/util/status-warning";
import TaskProperty from "./task-property";

export default function TaskProperties({
  task,
  statuses,
  customFields,
  followers,
  onStatusChange,
}: {
  task: TaskResponse;
  statuses: StatusOption[];
  /** Campos personalizados del proyecto, también los que la tarea no tiene. */
  customFields: CustomFieldResponse[];
  /** Dato de los seguidores, que se carga aparte. */
  followers: ReactNode;
  onStatusChange: (status: StatusOption) => void;
}) {
  const statusRef = useRef<HTMLButtonElement>(null);
  const [warnedStatus, setWarnedStatus] = useState<StatusOption | null>(null);
  const [warningOpen, setWarningOpen] = useState(false);

  function handleStatusSelect(status: StatusOption) {
    if (getStatusWarning(task, status.group)) {
      setWarnedStatus(status);
      setWarningOpen(true);
    } else {
      onStatusChange(status);
    }
  }

  return (
    <dl className="grid h-fit gap-4 rounded-lg border p-4 text-sm sm:max-lg:grid-cols-2">
      <TaskProperty label="Estatus">
        {task.readOnly ? (
          <TaskStatusBadge task={task} />
        ) : (
          <Select
            value={getTaskStatus(task).value}
            onValueChange={(value) => {
              const status = statuses.find((option) => option.value === value);
              if (status) handleStatusSelect(status);
            }}
          >
            <SelectTrigger ref={statusRef} aria-label="Estatus" className="w-full max-w-56">
              <SelectValue>
                <StatusLabel name={task.statusName} color={task.statusColor} />
              </SelectValue>
            </SelectTrigger>
            <SelectContent>
              <SelectGroup>
                {statuses.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    <StatusLabel {...option} />
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        )}
        <TaskBlockedBadge task={task} />
        <StatusWarningPopover
          task={task}
          group={warnedStatus?.group}
          open={warningOpen}
          onOpenChange={setWarningOpen}
          anchor={statusRef}
          align="start"
          onConfirmed={() => {
            if (warnedStatus) onStatusChange(warnedStatus);
          }}
        />
      </TaskProperty>
      <TaskProperty label="Responsables">
        {task.assignees.length > 0 ? (
          <ul className="flex min-w-0 flex-col gap-1.5">
            {task.assignees.map((assignee) => (
              <li key={assignee.userId} className="flex min-w-0 items-center gap-2">
                <AssigneeAvatar assignee={assignee} />
                <span className="min-w-0 wrap-anywhere">{assignee.name}</span>
              </li>
            ))}
          </ul>
        ) : (
          "Sin asignar"
        )}
      </TaskProperty>
      {followers}
      <TaskProperty label="Prioridad">
        <Badge className={priorityStyles[task.priority]}>{priorityLabels[task.priority]}</Badge>
      </TaskProperty>
      <TaskProperty label="Vencimiento">
        <LocalDateTime value={task.dueDate} />
        <TaskDueBadge task={task} />
      </TaskProperty>
      {task.startedAt && (
        <TaskProperty label="Empezada el">
          <LocalDateTime value={task.startedAt} withTime />
        </TaskProperty>
      )}
      {task.completedAt && (
        <TaskProperty label="Terminada el">
          <LocalDateTime value={task.completedAt} withTime />
        </TaskProperty>
      )}
      {task.parentTaskId && (
        <TaskProperty label="Tarea principal">
          <Link
            href={`/tasks/${task.parentTaskId}`}
            className="min-w-0 wrap-anywhere hover:underline"
          >
            {task.parentTaskTitle}
          </Link>
        </TaskProperty>
      )}
      <TaskProperty label="Proyecto">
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
      </TaskProperty>
      {task.listId && (
        <TaskProperty label="Lista">
          <Link
            href={`/projects/${task.projectId}?view=kanban&list=${task.listId}`}
            className="min-w-0 wrap-anywhere hover:underline"
          >
            {task.listName}
          </Link>
        </TaskProperty>
      )}
      {customFields.map((field) => {
        const value = task.customFields.find((item) => item.fieldId === field.id);
        return (
          <TaskProperty key={field.id} label={field.name}>
            {value ? (
              <CustomFieldValueText {...value} />
            ) : field.type === CustomFieldType.Checkbox ? (
              "No"
            ) : (
              <span className="text-muted-foreground">Sin valor</span>
            )}
          </TaskProperty>
        );
      })}
      <TaskProperty label="Creada por">
        <span className="min-w-0 wrap-anywhere">{task.createdByName ?? "Usuario"}</span>
      </TaskProperty>
      <TaskProperty label="Creada el">
        <LocalDateTime value={task.createdAt} withTime />
      </TaskProperty>
      <TaskProperty label="Última edición">
        <LocalDateTime value={task.updatedAt} withTime />
      </TaskProperty>
    </dl>
  );
}
