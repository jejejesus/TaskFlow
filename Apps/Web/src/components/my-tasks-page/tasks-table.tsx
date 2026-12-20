"use client";

import { HugeiconsIcon } from "@hugeicons/react";
import { MoreVerticalIcon, Delete02Icon, Copy02Icon, Edit03Icon } from "@hugeicons/core-free-icons";
import { statusLabels, priorityLabels, statusStyles, priorityStyles } from "@/lib/util/constants";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Badge } from "@/components/ui/badge";
import LocalDateTime from "@/components/local-datetime";
import { Button } from "@/components/ui/button";
import { TaskResponse } from "@/lib/api/tasks";

export default function TableTasks({ tasks }: { tasks: TaskResponse[] }) {
  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Tarea</TableHead>
          <TableHead>Estatus</TableHead>
          <TableHead>Prioridad</TableHead>
          <TableHead>Vencimiento</TableHead>
          <TableHead className="text-right">Acciones</TableHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {tasks.map((task) => (
          <TableRow key={task.id}>
            <TableCell className="font-medium">{task.title}</TableCell>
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
              <DropdownMenu>
                <DropdownMenuTrigger
                  render={
                    <Button
                      variant="ghost"
                      size="icon"
                      className="size-8"
                      aria-label={`Acciones de ${task.title}`}
                    >
                      <HugeiconsIcon icon={MoreVerticalIcon} strokeWidth={2} />
                    </Button>
                  }
                />
                <DropdownMenuContent align="end">
                  <DropdownMenuItem onClick={() => {}}>
                    <HugeiconsIcon icon={Edit03Icon} />
                    Editar
                  </DropdownMenuItem>
                  <DropdownMenuItem onClick={() => {}}>
                    <HugeiconsIcon icon={Copy02Icon} />
                    Duplicar
                  </DropdownMenuItem>
                  <DropdownMenuSeparator />
                  <DropdownMenuItem variant="destructive" onClick={() => {}}>
                    <HugeiconsIcon icon={Delete02Icon} />
                    Eliminar
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            </TableCell>
          </TableRow>
        ))}
      </TableBody>
    </Table>
  );
}
