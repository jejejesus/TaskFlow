import { useRef, useState, type ReactNode } from "react";
import Link from "next/link";
import LocalDateTime from "@/components/local-datetime";
import FinishTaskPopover from "@/components/my-tasks-page/finish-task-popover";
import { StatusLabel, TaskStatusBadge } from "@/components/status-label";
import { AssigneeAvatar } from "@/components/task-assignees";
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
import { getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import { leavesOpenSubtasks, type TaskResponse } from "@/lib/api/tasks";
import { DEFAULT_PROJECT_COLOR, priorityLabels, priorityStyles } from "@/lib/util/constants";

export default function TaskProperties({
  task,
  statuses,
  onStatusChange,
}: {
  task: TaskResponse;
  statuses: StatusOption[];
  onStatusChange: (status: StatusOption) => void;
}) {
  const statusRef = useRef<HTMLButtonElement>(null);
  const [finishStatus, setFinishStatus] = useState<StatusOption | null>(null);
  const [finishOpen, setFinishOpen] = useState(false);

  function handleStatusSelect(status: StatusOption) {
    if (leavesOpenSubtasks(task, status.group)) {
      setFinishStatus(status);
      setFinishOpen(true);
    } else {
      onStatusChange(status);
    }
  }

  return (
    <dl className="grid h-fit gap-4 rounded-lg border p-4 text-sm sm:max-lg:grid-cols-2">
      <Property label="Estatus">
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
        <FinishTaskPopover
          task={task}
          open={finishOpen}
          onOpenChange={setFinishOpen}
          anchor={statusRef}
          align="start"
          onConfirmed={() => {
            if (finishStatus) onStatusChange(finishStatus);
          }}
        />
      </Property>
      <Property label="Responsables">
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
      </Property>
      <Property label="Prioridad">
        <Badge className={priorityStyles[task.priority]}>{priorityLabels[task.priority]}</Badge>
      </Property>
      <Property label="Vencimiento">
        <LocalDateTime value={task.dueDate} />
        <TaskDueBadge task={task} />
      </Property>
      {task.parentTaskId && (
        <Property label="Tarea principal">
          <Link
            href={`/tasks/${task.parentTaskId}`}
            className="min-w-0 wrap-anywhere hover:underline"
          >
            {task.parentTaskTitle}
          </Link>
        </Property>
      )}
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
      {task.listId && (
        <Property label="Lista">
          <Link
            href={`/projects/${task.projectId}?view=kanban&list=${task.listId}`}
            className="min-w-0 wrap-anywhere hover:underline"
          >
            {task.listName}
          </Link>
        </Property>
      )}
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
