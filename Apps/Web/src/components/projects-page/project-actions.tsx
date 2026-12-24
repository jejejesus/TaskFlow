"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon, Edit03Icon, MoreVerticalIcon } from "@hugeicons/core-free-icons";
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

/** Menú de un proyecto. Eliminar se confirma en un Popover sobre el mismo botón. */
export default function ProjectActions({
  project,
  onEdit,
  onDeleted,
}: {
  project: ProjectResponse;
  onEdit: (project: ProjectResponse) => void;
  onDeleted: () => void;
}) {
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

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          render={
            <Button
              ref={triggerRef}
              variant="ghost"
              size="icon"
              className="size-8"
              aria-label={`Acciones de ${project.name}`}
            >
              <HugeiconsIcon icon={MoreVerticalIcon} strokeWidth={2} />
            </Button>
          }
        />
        <DropdownMenuContent align="end" className="w-auto min-w-40">
          <DropdownMenuItem onClick={() => onEdit(project)}>
            <HugeiconsIcon icon={Edit03Icon} />
            Editar
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem variant="destructive" onClick={askConfirmation}>
            <HugeiconsIcon icon={Delete02Icon} />
            Eliminar
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>

      <Popover
        open={confirmOpen}
        onOpenChange={(open) => {
          if (!pending) setConfirmOpen(open);
        }}
      >
        <PopoverContent anchor={triggerRef} finalFocus={triggerRef} align="end">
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
