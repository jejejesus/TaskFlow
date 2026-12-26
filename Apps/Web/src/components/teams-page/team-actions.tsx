"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon, Edit03Icon, MoreVerticalIcon } from "@hugeicons/core-free-icons";
import { deleteTeam } from "@/actions/teams-actions";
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
import type { TeamResponse } from "@/lib/api/teams";

/** Menú de un equipo. Solo se muestra a administradores. */
export default function TeamActions({
  team,
  onEdit,
  onDeleted,
}: {
  team: TeamResponse;
  onEdit: (team: TeamResponse) => void;
  onDeleted: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          ref={triggerRef}
          render={<Button variant="ghost" size="icon" className="size-8" />}
          aria-label={`Acciones de ${team.name}`}
        >
          <HugeiconsIcon icon={MoreVerticalIcon} strokeWidth={2} />
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end" className="w-auto min-w-40">
          <DropdownMenuItem onClick={() => onEdit(team)}>
            <HugeiconsIcon icon={Edit03Icon} />
            Editar
          </DropdownMenuItem>
          <DropdownMenuSeparator />
          <DropdownMenuItem variant="destructive" onClick={() => setConfirmOpen(true)}>
            <HugeiconsIcon icon={Delete02Icon} />
            Eliminar
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>

      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        title="¿Eliminar equipo?"
        description={`"${team.name}" se eliminará de manera permanente, junto con sus integrantes e invitaciones.`}
        confirmLabel="Eliminar"
        onConfirm={() => deleteTeam(team.id)}
        onConfirmed={() => {
          toast.add({ title: "Equipo eliminado", description: team.name, type: "success" });
          onDeleted();
        }}
      />
    </>
  );
}
