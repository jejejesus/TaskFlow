"use client";

import { useRef, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserRemove01Icon } from "@hugeicons/core-free-icons";
import { removeMember } from "@/actions/teams-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { Button } from "@/components/ui/button";
import { toast } from "@/components/ui/toast";

export default function RemoveMemberButton({
  teamId,
  userId,
  name,
  isCurrentUser,
  onRemoved,
}: {
  teamId: string;
  userId: string;
  name: string;
  isCurrentUser: boolean;
  onRemoved: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const label = isCurrentUser ? "Salir del equipo" : `Quitar a ${name} del equipo`;

  return (
    <>
      <Button
        ref={triggerRef}
        variant="ghost"
        size="icon"
        aria-label={label}
        title={label}
        onClick={() => setConfirmOpen(true)}
      >
        <HugeiconsIcon icon={UserRemove01Icon} strokeWidth={2} />
      </Button>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        title={isCurrentUser ? "¿Salir del equipo?" : "¿Quitar del equipo?"}
        description={
          isCurrentUser
            ? "Perderás el acceso a los proyectos del equipo."
            : `${name} perderá el acceso a los proyectos del equipo.`
        }
        confirmLabel={isCurrentUser ? "Salir" : "Quitar"}
        onConfirm={() => removeMember(teamId, userId)}
        onConfirmed={() => {
          toast.add({
            title: isCurrentUser ? "Saliste del equipo" : "Integrante quitado",
            description: isCurrentUser ? undefined : name,
            type: "success",
          });
          onRemoved();
        }}
      />
    </>
  );
}
