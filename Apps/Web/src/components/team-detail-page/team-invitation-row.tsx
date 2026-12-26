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

  return (
    <TableRow>
      <TableCell className="font-medium">{invitation.email}</TableCell>
      <TableCell>
        <TeamRoleBadge role={invitation.role} />
      </TableCell>
      <TableCell>
        <Badge className={invitationStatusStyles[invitation.status]}>
          {invitationStatusLabels[invitation.status]}
        </Badge>
      </TableCell>
      <TableCell className="text-muted-foreground">
        {/* Una invitación ya respondida no vence. */}
        {isPending || invitation.status === TeamInvitationStatus.Expired ? (
          <LocalDateTime value={invitation.expiresAt} />
        ) : (
          "—"
        )}
      </TableCell>
      <TableCell className="text-right">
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
