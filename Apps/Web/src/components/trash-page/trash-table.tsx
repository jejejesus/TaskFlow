import LocalDateTime from "@/components/local-datetime";
import ReadOnlyBadge from "@/components/read-only-badge";
import { AssigneeAvatar } from "@/components/task-assignees";
import TaskIdentifier from "@/components/task-identifier";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { isInactive } from "@/lib/api/projects";
import type { TrashedTaskResponse } from "@/lib/api/trash";
import { DEFAULT_PROJECT_COLOR } from "@/lib/util/constants";
import { stackedTable } from "@/lib/util/stacked-table";
import { cn } from "@/lib/util/utils";
import DeletePermanentlyButton from "./delete-permanently-button";
import RestoreButton from "./restore-button";
import TrashExpiry from "./trash-expiry";

export default function TrashTable({
  tasks,
  onChanged,
}: {
  tasks: TrashedTaskResponse[];
  onChanged: () => void;
}) {
  return (
    <Table className={stackedTable.table}>
      <TableHeader className={stackedTable.header}>
        <TableRow>
          <TableHead>Tarea</TableHead>
          <TableHead>Proyecto</TableHead>
          <TableHead>Eliminada por</TableHead>
          <TableHead>Fecha</TableHead>
          <TableHead>Se borra</TableHead>
          <TableHead className="text-right">Acciones</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody className={stackedTable.body}>
        {tasks.map((task) => (
          <TableRow key={task.id} className={stackedTable.row}>
            <TableCell
              className={cn(
                "w-2/5 max-w-0 min-w-48 truncate font-medium max-md:text-sm",
                stackedTable.full,
                "max-md:max-w-none",
              )}
              title={task.title}
            >
              {task.title}
              <TaskIdentifier task={task} className="block" />
              {task.parentTaskId && (
                <p className="truncate text-xs font-normal text-muted-foreground">
                  Subtarea de {task.parentTaskTitle}
                </p>
              )}
              {task.parentIsInTrash && (
                <p className="text-xs font-normal whitespace-normal text-muted-foreground">
                  Restaura antes su tarea principal
                </p>
              )}
              {task.subtaskCount > 0 && (
                <p className="text-xs font-normal text-muted-foreground">
                  {task.subtaskCount === 1 ? "1 subtarea" : `${task.subtaskCount} subtareas`}
                </p>
              )}
            </TableCell>
            <TableCell
              className={cn(
                "w-1/5 max-w-0 min-w-32 max-md:w-auto max-md:max-w-full max-md:min-w-0",
                stackedTable.cell,
                !task.projectName && "max-md:hidden",
              )}
              title={task.projectName ?? undefined}
            >
              {task.projectName ? (
                <Badge variant="outline" className="max-w-full">
                  <span
                    className="size-2 shrink-0 rounded-full"
                    style={{ backgroundColor: task.projectColor ?? DEFAULT_PROJECT_COLOR }}
                  />
                  <span className="truncate">{task.projectName}</span>
                </Badge>
              ) : (
                <span className="text-muted-foreground">Sin proyecto</span>
              )}
            </TableCell>
            <TableCell className={stackedTable.cell}>
              <div className="flex items-center gap-2">
                <AssigneeAvatar
                  assignee={{ name: task.deletedByName, profilePhotoUrl: task.deletedByPhotoUrl }}
                />
                <span className="max-w-40 truncate" title={task.deletedByName}>
                  <span className="sr-only">Eliminada por </span>
                  {task.deletedByName}
                </span>
              </div>
            </TableCell>
            <TableCell className={cn("text-muted-foreground", stackedTable.cell)}>
              <LocalDateTime value={task.deletedAt} withTime />
            </TableCell>
            <TableCell className={stackedTable.cell}>
              <span className="text-muted-foreground md:sr-only">Se borra: </span>
              <TrashExpiry expiresAt={task.expiresAt} />
            </TableCell>
            <TableCell className={cn("max-md:ml-auto", stackedTable.cell)}>
              <div className="flex items-center justify-end gap-1">
                {task.projectStatus !== null && isInactive(task.projectStatus) ? (
                  <ReadOnlyBadge projectStatus={task.projectStatus} />
                ) : (
                  <>
                    <RestoreButton task={task} onRestored={onChanged} />
                    <DeletePermanentlyButton task={task} onDeleted={onChanged} />
                  </>
                )}
              </div>
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
