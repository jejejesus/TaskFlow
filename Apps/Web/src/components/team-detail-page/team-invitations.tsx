"use client";

import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserAdd01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import type { TeamInvitationResponse } from "@/lib/api/teams";
import { stackedTable } from "@/lib/util/stacked-table";
import InviteDrawer from "./invite-drawer";
import TeamInvitationRow from "./team-invitation-row";

/** Invitaciones del equipo. Solo se muestra a administradores. */
export default function TeamInvitations({
  teamId,
  invitations,
  onChanged,
}: {
  teamId: string;
  invitations: TeamInvitationResponse[];
  onChanged: () => void;
}) {
  const [formOpen, setFormOpen] = useState(false);

  return (
    <section aria-labelledby="team-invitations-title" className="flex flex-col gap-2">
      <div className="flex items-center justify-between gap-2">
        <h2 id="team-invitations-title" className="text-lg font-semibold">
          Invitaciones
        </h2>
        <Button onClick={() => setFormOpen(true)}>
          <HugeiconsIcon icon={UserAdd01Icon} strokeWidth={2} data-icon="inline-start" />
          Invitar
        </Button>
      </div>
      {invitations.length === 0 ? (
        <p className="text-sm text-muted-foreground">Este equipo no tiene invitaciones.</p>
      ) : (
        <Table className={stackedTable.table}>
          <TableHeader className={stackedTable.header}>
            <TableRow>
              <TableHead>Correo</TableHead>
              <TableHead>Rol</TableHead>
              <TableHead>Estatus</TableHead>
              <TableHead>Vencimiento</TableHead>
              <TableHead>
                <span className="sr-only">Acciones</span>
              </TableHead>
            </TableRow>
          </TableHeader>
          <TableBody className={stackedTable.body}>
            {invitations.map((invitation) => (
              <TeamInvitationRow
                key={invitation.id}
                invitation={invitation}
                onRevoked={onChanged}
              />
            ))}
          </TableBody>
        </Table>
      )}
      <InviteDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        teamId={teamId}
        onInvited={onChanged}
      />
    </section>
  );
}
