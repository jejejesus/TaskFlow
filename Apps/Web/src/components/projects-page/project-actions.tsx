"use client";

import Link from "next/link";
import { useRef, useState, type ComponentProps, type ReactElement } from "react";
import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";
import {
  Delete02Icon,
  Edit03Icon,
  FolderIcon,
  KanbanIcon,
  LeftToRightListBulletIcon,
  MoreVerticalIcon,
} from "@hugeicons/core-free-icons";
import { deleteProject } from "@/actions/projects-actions";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  Popover,
  PopoverContent,
  PopoverDescription,
  PopoverHeader,
  PopoverTitle,
} from "@/components/ui/popover";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import type { ProjectResponse } from "@/lib/api/projects";

/**
 * Menú de un proyecto. Eliminar se confirma en un Popover sobre el mismo botón.
 * `trigger` reemplaza el botón y `showView` agrega el enlace al detalle. En un proyecto de solo
 * lectura únicamente queda ese enlace.
 */
export default function ProjectActions({
  project,
  onEdit,
  onConfigureStatuses,
  onManageLists,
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
  onDeleted: () => void;
  trigger?: ReactElement;
  icon?: IconSvgElement;
  showView?: boolean;
  onView?: () => void;
} & Pick<ComponentProps<typeof DropdownMenuContent>, "side" | "align">) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function askConfirmation() {
    setError(null);
    setConfirmOpen(true);
  }

  async function handleDelete() {
    if (pending) return;
    setPending(true);
    setError(null);
    try {
      const result = await deleteProject(project.id);
      if (!result.ok) {
        setError(result.error);
        return;
      }
      setConfirmOpen(false);
      toast.add({ title: "Proyecto eliminado", description: project.name, type: "success" });
      onDeleted();
    } catch {
      setError("No se pudo conectar con el servidor.");
    } finally {
      setPending(false);
    }
  }

  if (project.readOnly && !showView) return null;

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
              <DropdownMenuSeparator />
              <DropdownMenuItem variant="destructive" onClick={askConfirmation}>
                <HugeiconsIcon icon={Delete02Icon} />
                Eliminar
              </DropdownMenuItem>
            </>
          )}
        </DropdownMenuContent>
      </DropdownMenu>

      <Popover
        open={confirmOpen}
        onOpenChange={(open) => {
          if (!pending) setConfirmOpen(open);
        }}
      >
        <PopoverContent anchor={triggerRef} finalFocus={triggerRef} side={side} align={align}>
          <PopoverHeader>
            <PopoverTitle>¿Eliminar proyecto?</PopoverTitle>
            <PopoverDescription className="wrap-anywhere">
              {`"${project.name}" se eliminará de manera permanente.`}
            </PopoverDescription>
          </PopoverHeader>
          {error && (
            <p role="alert" className="text-destructive">
              {error}
            </p>
          )}
          <div className="flex justify-end gap-2">
            <Button variant="outline" disabled={pending} onClick={() => setConfirmOpen(false)}>
              Cancelar
            </Button>
            <Button variant="destructive" disabled={pending} onClick={() => void handleDelete()}>
              {pending && <Spinner />}
              Eliminar
            </Button>
          </div>
        </PopoverContent>
      </Popover>
    </>
  );
}
