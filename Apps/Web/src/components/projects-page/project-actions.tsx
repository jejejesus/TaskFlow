"use client";

import Link from "next/link";
import { useRef, useState, type ComponentProps, type ReactElement } from "react";
import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";
import {
  Archive01Icon,
  ArchiveRestoreIcon,
  Delete02Icon,
  Edit03Icon,
  FolderCheckIcon,
  FolderIcon,
  KanbanIcon,
  LeftToRightListBulletIcon,
  MoreVerticalIcon,
  TextIcon,
} from "@hugeicons/core-free-icons";
import { changeProjectStatus, deleteProject } from "@/actions/projects-actions";
import { countProjectTrash } from "@/actions/trash-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { toast } from "@/components/ui/toast";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";

type Confirmation = ProjectLifecycleStatus | "delete";

type ConfirmationContent = Omit<
  ComponentProps<typeof ConfirmPopover>,
  "open" | "onOpenChange" | "anchor"
>;

/**
 * Menú de un proyecto. Cambiar su estado y eliminarlo se confirman en un Popover sobre el mismo
 * botón. `trigger` reemplaza el botón y `showView` agrega el enlace al detalle. Si el rol no permite
 * administrarlo, únicamente queda ese enlace.
 */
export default function ProjectActions({
  project,
  onEdit,
  onConfigureStatuses,
  onManageLists,
  onConfigureFields,
  onStatusChanged,
  onDeleted,
  trigger = <Button variant="ghost" size="icon" className="size-8" />,
  icon = MoreVerticalIcon,
  showView = false,
  onView,
  side,
  align = "end",
}: {
  project: ProjectResponse;
  onEdit: (project: ProjectResponse) => void;
  /** Sin él, no se ofrece configurar los estatus. */
  onConfigureStatuses?: () => void;
  /** Sin él, no se ofrece administrar las listas. */
  onManageLists?: () => void;
  /** Sin él, no se ofrece configurar los campos personalizados. */
  onConfigureFields?: () => void;
  /** Se archivó, se cerró o se reactivó. */
  onStatusChanged: () => void;
  onDeleted: () => void;
  trigger?: ReactElement;
  icon?: IconSvgElement;
  showView?: boolean;
  onView?: () => void;
} & Pick<ComponentProps<typeof DropdownMenuContent>, "side" | "align">) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmation, setConfirmation] = useState<Confirmation>("delete");
  const [confirmOpen, setConfirmOpen] = useState(false);
  /** Tareas en la papelera; null mientras se cuentan. */
  const [trashCount, setTrashCount] = useState<number | null>(null);

  function askConfirmation(next: Confirmation) {
    setConfirmation(next);
    setConfirmOpen(true);
    if (next === "delete") void loadTrashCount();
  }

  // Si falla, la API rechaza la eliminación cuando hay tareas en la papelera.
  async function loadTrashCount() {
    setTrashCount(null);
    const result = await countProjectTrash(project.id).catch(() => null);
    setTrashCount(result?.ok ? result.data : 0);
  }

  function changeStatus(
    status: ProjectLifecycleStatus,
    done: string,
  ): Pick<ConfirmationContent, "variant" | "onConfirm" | "onConfirmed"> {
    return {
      variant: "default",
      onConfirm: () => changeProjectStatus(project.id, status),
      onConfirmed: () => {
        toast.add({ title: done, description: project.name, type: "success" });
        onStatusChanged();
      },
    };
  }

  const readOnlyNotice =
    "Sus tareas quedarán de solo lectura y saldrán de Mis tareas. Puedes reactivarlo después.";
  const confirmations: Record<Confirmation, ConfirmationContent> = {
    [ProjectLifecycleStatus.Active]: {
      title: "¿Reactivar proyecto?",
      description: `Se podrá volver a trabajar en "${project.name}" y en sus tareas.`,
      confirmLabel: "Reactivar",
      ...changeStatus(ProjectLifecycleStatus.Active, "Proyecto reactivado"),
    },
    [ProjectLifecycleStatus.Archived]: {
      title: "¿Archivar proyecto?",
      description: `"${project.name}" se guardará como archivado. ${readOnlyNotice}`,
      confirmLabel: "Archivar",
      ...changeStatus(ProjectLifecycleStatus.Archived, "Proyecto archivado"),
    },
    [ProjectLifecycleStatus.Closed]: {
      title: "¿Cerrar proyecto?",
      description: `"${project.name}" se dará por terminado. ${readOnlyNotice}`,
      confirmLabel: "Cerrar proyecto",
      ...changeStatus(ProjectLifecycleStatus.Closed, "Proyecto cerrado"),
    },
    delete: {
      title: "¿Eliminar proyecto?",
      description:
        `"${project.name}" se eliminará de manera permanente` + describeTrash(trashCount ?? 0),
      confirmLabel: "Eliminar",
      confirmDisabled: trashCount === null,
      onConfirm: () => deleteProject(project.id, Boolean(trashCount)),
      onConfirmed: () => {
        toast.add({ title: "Proyecto eliminado", description: project.name, type: "success" });
        onDeleted();
      },
    },
  };

  if (!project.canManage && !showView) return null;

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          ref={triggerRef}
          render={trigger}
          aria-label={`Acciones de ${project.name}`}
        >
          <HugeiconsIcon icon={icon} strokeWidth={2} />
        </DropdownMenuTrigger>
        <DropdownMenuContent side={side} align={align} className="w-auto min-w-40">
          {showView && (
            <DropdownMenuItem
              render={<Link href={`/projects/${project.id}?view=kanban`} />}
              onClick={onView}
            >
              <HugeiconsIcon icon={FolderIcon} />
              Ver proyecto
            </DropdownMenuItem>
          )}
          {!project.readOnly && (
            <>
              <DropdownMenuItem onClick={() => onEdit(project)}>
                <HugeiconsIcon icon={Edit03Icon} />
                Editar
              </DropdownMenuItem>
              {onConfigureStatuses && (
                <DropdownMenuItem onClick={onConfigureStatuses}>
                  <HugeiconsIcon icon={KanbanIcon} />
                  Configurar estatus
                </DropdownMenuItem>
              )}
              {onManageLists && (
                <DropdownMenuItem onClick={onManageLists}>
                  <HugeiconsIcon icon={LeftToRightListBulletIcon} />
                  Administrar listas
                </DropdownMenuItem>
              )}
              {onConfigureFields && (
                <DropdownMenuItem onClick={onConfigureFields}>
                  <HugeiconsIcon icon={TextIcon} />
                  Configurar campos
                </DropdownMenuItem>
              )}
              <DropdownMenuSeparator />
            </>
          )}
          {project.canManage && (
            <>
              {project.status !== ProjectLifecycleStatus.Active && (
                <DropdownMenuItem onClick={() => askConfirmation(ProjectLifecycleStatus.Active)}>
                  <HugeiconsIcon icon={ArchiveRestoreIcon} />
                  Reactivar
                </DropdownMenuItem>
              )}
              {project.status !== ProjectLifecycleStatus.Archived && (
                <DropdownMenuItem onClick={() => askConfirmation(ProjectLifecycleStatus.Archived)}>
                  <HugeiconsIcon icon={Archive01Icon} />
                  Archivar
                </DropdownMenuItem>
              )}
              {project.status !== ProjectLifecycleStatus.Closed && (
                <DropdownMenuItem onClick={() => askConfirmation(ProjectLifecycleStatus.Closed)}>
                  <HugeiconsIcon icon={FolderCheckIcon} />
                  Cerrar
                </DropdownMenuItem>
              )}
              <DropdownMenuSeparator />
              <DropdownMenuItem variant="destructive" onClick={() => askConfirmation("delete")}>
                <HugeiconsIcon icon={Delete02Icon} />
                Eliminar
              </DropdownMenuItem>
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>

      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        side={side}
        align={align}
        {...confirmations[confirmation]}
      />
    </>
  );
}

function describeTrash(count: number) {
  if (count === 0) return ".";
  if (count === 1) return ", junto con la tarea que está en la papelera.";
  return `, junto con las ${count} tareas que están en la papelera.`;
}
