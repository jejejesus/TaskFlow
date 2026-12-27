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
import TaskProperty from "./task-property";

export default function TaskProperties({
  task,
  statuses,
  followers,
  onStatusChange,
}: {
  task: TaskResponse;
  statuses: StatusOption[];
  /** Dato de los seguidores, que se carga aparte. */
  followers: ReactNode;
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
