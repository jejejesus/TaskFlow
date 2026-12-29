"use client";

import Link from "next/link";
import { priorityLabels, priorityStyles } from "@/lib/util/constants";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { cn } from "@/lib/util/utils";
import { Badge } from "@/components/ui/badge";
import ChecklistProgress from "@/components/checklist-progress";
import LocalDateTime from "@/components/local-datetime";
import { TaskStatusBadge } from "@/components/status-label";
import SubtaskProgress from "@/components/subtask-progress";
import TaskAssignees from "@/components/task-assignees";
import TaskBlockedBadge from "@/components/task-blocked-badge";
import TaskDueBadge from "@/components/task-due-badge";
import TaskIdentifier from "@/components/task-identifier";
import type { StatusOption } from "@/lib/api/statuses";
import type { TaskResponse } from "@/lib/api/tasks";
import ReadOnlyBadge from "@/components/read-only-badge";
import { stackedTable } from "@/lib/util/stacked-table";
import TaskActions from "./task-actions";

export default function TableTasks({
  tasks,
  onEdit,
  onStatusChange,
  onChanged,
}: {
  tasks: TaskResponse[];
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: StatusOption) => void;
  onChanged: () => void;
}) {
  return (
    <Table className={stackedTable.table}>
      <TableHeader className={stackedTable.header}>
        <TableRow>
          <TableHead>Tarea</TableHead>
          <TableHead>Proyecto</TableHead>
          <TableHead>Responsables</TableHead>
          <TableHead>Estatus</TableHead>
          <TableHead>Prioridad</TableHead>
          <TableHead>Vencimiento</TableHead>
          <TableHead className="text-right">Acciones</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody className={stackedTable.body}>
        {tasks.map((task) => (
          <TableRow key={task.id} className={stackedTable.row}>
            <TableCell
              className={cn(
                "w-2/5 max-w-0 min-w-48 truncate font-medium max-md:text-sm",
                stackedTable.main,
              )}
              title={task.title}
            >
              <Link href={`/tasks/${task.id}`} className="hover:underline">
                {task.title}
              </Link>
              <TaskIdentifier task={task} className="block" />
              {task.parentTaskId && (
                <p className="truncate text-xs font-normal text-muted-foreground">
                  Subtarea de{" "}
                  <Link
                    href={`/tasks/${task.parentTaskId}`}
                    title={task.parentTaskTitle ?? undefined}
                    className="hover:underline"
                  >
                    {task.parentTaskTitle}
                  </Link>
                </p>
              )}
              <div className="flex items-center gap-2 empty:hidden">
                <SubtaskProgress task={task} />
                <ChecklistProgress task={task} />
              </div>
            </TableCell>
            <TableCell
              className={cn(
                "w-1/4 max-w-0 min-w-36 max-md:w-auto max-md:max-w-full max-md:min-w-0",
                stackedTable.detail,
                !task.projectName && "max-md:hidden",
              )}
              title={task.projectName ?? undefined}
            >
              {task.projectName && (
                <Badge variant="outline" className="max-w-full">
                  <span
                    className="size-2 shrink-0 rounded-full bg-muted-foreground"
                    style={task.projectColor ? { backgroundColor: task.projectColor } : undefined}
                  />
                  <span className="truncate">{task.projectName}</span>
                </Badge>
              )}
              {task.listName && (
                <p className="truncate pt-0.5 text-xs text-muted-foreground" title={task.listName}>
                  {task.listName}
                </p>
              )}
            </TableCell>
            <TableCell
              className={cn(
                "text-muted-foreground",
                stackedTable.detail,
                task.assignees.length === 0 && "max-md:hidden",
              )}
            >
              {task.assignees.length > 0 ? (
                <TaskAssignees assignees={task.assignees} />
              ) : (
                "Sin asignar"
              )}
            </TableCell>
            <TableCell className={stackedTable.detail}>
              <div className="flex flex-wrap items-center gap-1">
                <TaskStatusBadge task={task} />
                <TaskBlockedBadge task={task} />
              </div>
            </TableCell>
            <TableCell className={stackedTable.detail}>
              <Badge className={priorityStyles[task.priority] ?? "bg-muted text-muted-foreground"}>
                {priorityLabels[task.priority] ?? "Desconocido"}
              </Badge>
            </TableCell>
            <TableCell className={stackedTable.detail}>
              <div className="flex items-center gap-2">
                <LocalDateTime value={task.dueDate} />
                <TaskDueBadge task={task} />
              </div>
            </TableCell>
            <TableCell
              className={cn("text-right", task.readOnly ? stackedTable.detail : stackedTable.cell)}
            >
              {task.readOnly ? (
                <ReadOnlyBadge projectStatus={task.projectStatus} />
              ) : (
                <TaskActions
                  task={task}
                  onEdit={onEdit}
                  onStatusChange={onStatusChange}
                  onDuplicated={onChanged}
                  onConverted={onChanged}
                  onDeleted={onChanged}
                />
              )}
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
