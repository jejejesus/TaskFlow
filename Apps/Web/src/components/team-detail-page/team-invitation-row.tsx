"use client";

import { useRef, useState } from "react";
import { revokeInvitation } from "@/actions/teams-actions";
import ConfirmPopover from "@/components/confirm-popover";
import LocalDateTime from "@/components/local-datetime";
import TeamRoleBadge from "@/components/teams-page/team-role-badge";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { TableCell, TableRow } from "@/components/ui/table";
import { toast } from "@/components/ui/toast";
import { TeamInvitationStatus, type TeamInvitationResponse } from "@/lib/api/teams";
import { invitationStatusLabels, invitationStatusStyles } from "@/lib/util/constants";
import { stackedTable } from "@/lib/util/stacked-table";
import { cn } from "@/lib/util/utils";

export default function TeamInvitationRow({
  invitation,
  onRevoked,
}: {
  invitation: TeamInvitationResponse;
  onRevoked: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const isPending = invitation.status === TeamInvitationStatus.Pending;

  // Una invitación ya respondida no vence.
  const hasExpiration = isPending || invitation.status === TeamInvitationStatus.Expired;

  return (
    <TableRow className={stackedTable.row}>
      <TableCell
        className={cn(
          "font-medium",
          stackedTable.main,
          isPending ? "max-md:basis-[calc(100%-5.5rem)]" : "max-md:basis-full",
        )}
      >
        {invitation.email}
      </TableCell>
      <TableCell className={stackedTable.detail}>
        <TeamRoleBadge role={invitation.role} />
      </TableCell>
      <TableCell className={stackedTable.detail}>
        <Badge className={invitationStatusStyles[invitation.status]}>
          {invitationStatusLabels[invitation.status]}
        </Badge>
      </TableCell>
      <TableCell
        className={cn(
          "text-muted-foreground",
          stackedTable.detail,
          !hasExpiration && "max-md:hidden",
        )}
      >
        {hasExpiration ? (
          <>
            <span className="md:hidden">{isPending ? "Vence el " : "Venció el "}</span>
            <LocalDateTime value={invitation.expiresAt} />
          </>
        ) : (
          "—"
        )}
      </TableCell>
      <TableCell
        className={cn(
          "text-right max-md:ml-auto",
          stackedTable.cell,
          !isPending && "max-md:hidden",
        )}
      >
        {isPending && (
          <>
            <Button
              ref={triggerRef}
              variant="outline"
              aria-label={`Revocar la invitación de ${invitation.email}`}
              onClick={() => setConfirmOpen(true)}
            >
              Revocar
            </Button>
            <ConfirmPopover
              open={confirmOpen}
              onOpenChange={setConfirmOpen}
              anchor={triggerRef}
              title="¿Revocar invitación?"
              description={`${invitation.email} ya no podrá unirse al equipo con esta invitación.`}
              confirmLabel="Revocar"
              onConfirm={() => revokeInvitation(invitation.teamId, invitation.id)}
              onConfirmed={() => {
                toast.add({
                  title: "Invitación revocada",
                  description: invitation.email,
                  type: "success",
                });
                onRevoked();
              }}
            />
          </>
        )}
      </TableCell>
    </TableRow>
  );
}
