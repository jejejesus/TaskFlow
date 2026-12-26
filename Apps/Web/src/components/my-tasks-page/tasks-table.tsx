"use client";

import { statusLabels, priorityLabels, statusStyles, priorityStyles } from "@/lib/util/constants";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import LocalDateTime from "@/components/local-datetime";
import type { TaskCurrentStatus, TaskResponse } from "@/lib/api/tasks";
import ReadOnlyBadge from "@/components/read-only-badge";
import TaskActions from "./task-actions";

export default function TableTasks({
  tasks,
  onEdit,
  onStatusChange,
  onChanged,
}: {
  tasks: TaskResponse[];
  onEdit: (task: TaskResponse) => void;
  onStatusChange: (task: TaskResponse, status: TaskCurrentStatus) => void;
  onChanged: () => void;
}) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Tarea</TableHead>
          <TableHead>Proyecto</TableHead>
          <TableHead>Estatus</TableHead>
          <TableHead>Prioridad</TableHead>
          <TableHead>Vencimiento</TableHead>
          <TableHead className="text-right">Acciones</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {tasks.map((task) => (
          <TableRow key={task.id}>
            <TableCell className="max-w-96 truncate font-medium" title={task.title}>
              {task.title}
            </TableCell>
            <TableCell className="max-w-96" title={task.projectName ?? ""}>
              {task.projectName && (
                <Badge variant="outline" className="max-w-full">
                  <span
                    className="size-2 shrink-0 rounded-full bg-muted-foreground"
                    style={task.projectColor ? { backgroundColor: task.projectColor } : undefined}
                  />
                  <span className="truncate">{task.projectName}</span>
                </Badge>
              )}
            </TableCell>
            <TableCell>
              <Badge className={statusStyles[task.status] ?? "bg-muted text-muted-foreground"}>
                {statusLabels[task.status] ?? "Desconocido"}
              </Badge>
            </TableCell>
            <TableCell>
              <Badge className={priorityStyles[task.priority] ?? "bg-muted text-muted-foreground"}>
                {priorityLabels[task.priority] ?? "Desconocido"}
              </Badge>
            </TableCell>
            <TableCell>
              <LocalDateTime value={task.dueDate} />
            </TableCell>
            <TableCell className="text-right">
              {task.readOnly ? (
                <ReadOnlyBadge />
              ) : (
                <TaskActions
                  task={task}
                  onEdit={onEdit}
                  onStatusChange={onStatusChange}
                  onChanged={onChanged}
                />
              )}
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
