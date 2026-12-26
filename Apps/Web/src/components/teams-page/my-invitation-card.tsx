"use client";

import { useRef, useState } from "react";
import { acceptInvitation, rejectInvitation } from "@/actions/teams-actions";
import ConfirmPopover from "@/components/confirm-popover";
import LocalDateTime from "@/components/local-datetime";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import type { TeamInvitationResponse } from "@/lib/api/teams";
import { teamRoleDescriptions } from "@/lib/util/constants";
import TeamRoleBadge from "./team-role-badge";

export default function MyInvitationCard({
  invitation,
  onAnswered,
}: {
  invitation: TeamInvitationResponse;
  onAnswered: () => void;
}) {
  const rejectRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [accepting, setAccepting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleAccept() {
    if (accepting) return;
    setAccepting(true);
    setError(null);
    try {
      const result = await acceptInvitation(invitation.id);
      if (!result.ok) {
        setError(result.error);
        return;
      }
      toast.add({ title: "Te uniste al equipo", description: result.data.name, type: "success" });
      onAnswered();
    } catch {
      setError("No se pudo conectar con el servidor.");
    } finally {
      setAccepting(false);
    }
  }

  return (
    <Card className="h-full">
      <CardHeader>
        <CardTitle className="wrap-anywhere">
          <h3>{invitation.teamName}</h3>
        </CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-2 text-muted-foreground">
        {invitation.invitedByName && (
          <p className="wrap-anywhere">Te invitó {invitation.invitedByName}.</p>
        )}
        <div className="flex flex-wrap items-center gap-2">
          <TeamRoleBadge role={invitation.role} />
          <span>{teamRoleDescriptions[invitation.role]}</span>
        </div>
        <p>
          Vence el <LocalDateTime value={invitation.expiresAt} />.
        </p>
        {error && (
          <p role="alert" className="text-destructive">
            {error}
          </p>
        )}
      </CardContent>
      <CardFooter className="mt-auto justify-end gap-2">
        <Button
          ref={rejectRef}
          variant="outline"
          disabled={accepting}
          onClick={() => setConfirmOpen(true)}
        >
          Rechazar
        </Button>
        <Button disabled={accepting} onClick={() => void handleAccept()}>
          {accepting && <Spinner />}
          Aceptar
        </Button>
      </CardFooter>
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={rejectRef}
        title="¿Rechazar invitación?"
        description={`Para unirte después a "${invitation.teamName}" necesitarás otra invitación.`}
        confirmLabel="Rechazar"
        onConfirm={() => rejectInvitation(invitation.id)}
        onConfirmed={() => {
          toast.add({
            title: "Invitación rechazada",
            description: invitation.teamName,
            type: "success",
          });
          onAnswered();
        }}
      />
    </Card>
  );
}
