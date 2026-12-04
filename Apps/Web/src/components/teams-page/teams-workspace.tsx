"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  Add01Icon,
  ArrowRight01Icon,
  Cancel01Icon,
  Mail01Icon,
  Tick02Icon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardAction, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { toast } from "@/components/ui/toast";
import TeamFormDialog from "@/components/teams-page/team-form";
import { acceptInvitationAction, rejectInvitationAction } from "@/actions/team-actions";
import {
  TeamInvitationStatus,
  TeamRole,
  teamRoleLabels,
  type TeamInvitationResponse,
  type TeamResponse,
} from "@/lib/api/teams";

const roleVariant = {
  [TeamRole.Admin]: "default",
  [TeamRole.Member]: "secondary",
  [TeamRole.Viewer]: "outline",
} as const;

export function TeamsWorkspace({
  teams,
  invitations,
}: {
  teams: TeamResponse[];
  invitations: TeamInvitationResponse[];
}) {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const [editing, setEditing] = useState<TeamResponse | null>(null);
  const [processing, setProcessing] = useState<string | null>(null);

  async function respond(invitation: TeamInvitationResponse, accept: boolean) {
    if (processing) return;
    setProcessing(invitation.id);
    try {
      const result = accept
        ? await acceptInvitationAction(invitation.id)
        : await rejectInvitationAction(invitation.id);
      if (!result.success) {
        toast.add({ title: "No se pudo procesar la invitación", description: result.error });
        return;
      }
      toast.add({
        title: accept ? "Invitación aceptada" : "Invitación rechazada",
        description: invitation.teamName,
        type: "success",
      });
      router.refresh();
    } catch {
      toast.add({ title: "No se pudo procesar la invitación" });
    } finally {
      setProcessing(null);
    }
  }

  const pendingInvitations = invitations.filter(
    (invitation) => invitation.status === TeamInvitationStatus.Pending,
  );

  return (
    <div className="flex flex-col gap-8">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Button
          onClick={() => {
            setEditing(null);
            setOpen(true);
          }}
        >
          <HugeiconsIcon icon={Add01Icon} />
          Crear equipo
        </Button>
        <p className="text-sm text-muted-foreground">
          {teams.length} {teams.length === 1 ? "equipo" : "equipos"}
        </p>
      </div>

      <TeamFormDialog
        key={editing?.id ?? "new"}
        open={open}
        onOpenChange={setOpen}
        team={editing}
        onSaved={() => router.refresh()}
      />

      {pendingInvitations.length > 0 && (
        <section aria-labelledby="pending-invitations" className="flex flex-col gap-3">
          <div>
            <h2 id="pending-invitations" className="text-lg font-semibold">
              Invitaciones pendientes
            </h2>
            <p className="text-sm text-muted-foreground">
              Acepta una invitación para unirte a un equipo.
            </p>
          </div>
          <div className="flex flex-col gap-2">
            {pendingInvitations.map((invitation) => (
              <Card key={invitation.id}>
                <CardHeader>
                  <CardAction className="flex gap-2">
                    <Button
                      size="sm"
                      disabled={processing === invitation.id}
                      onClick={() => respond(invitation, true)}
                    >
                      <HugeiconsIcon icon={Tick02Icon} />
                      Aceptar
                    </Button>
                    <Button
                      size="sm"
                      variant="outline"
                      disabled={processing === invitation.id}
                      onClick={() => respond(invitation, false)}
                    >
                      <HugeiconsIcon icon={Cancel01Icon} />
                      Rechazar
                    </Button>
                  </CardAction>
                  <CardTitle className="flex items-center gap-2">
                    <HugeiconsIcon icon={Mail01Icon} className="text-muted-foreground" />
                    {invitation.teamName}
                  </CardTitle>
                  <CardDescription>
                    Invitación como {teamRoleLabels[invitation.role].toLowerCase()}
                    {invitation.invitedByName ? ` de ${invitation.invitedByName}` : ""}.
                  </CardDescription>
                </CardHeader>
              </Card>
            ))}
          </div>
        </section>
      )}

      {teams.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={UserGroupIcon} strokeWidth={2} />
            </EmptyMedia>
            <EmptyTitle>Aún no perteneces a ningún equipo</EmptyTitle>
            <EmptyDescription>
              Crea un equipo para invitar a otras personas y compartir proyectos.
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
      ) : (
        <section aria-labelledby="teams-heading" className="flex flex-col gap-3">
          <h2 id="teams-heading" className="text-lg font-semibold">
            Tus equipos
          </h2>
          <div className="flex flex-wrap gap-3">
            {teams.map((team) => (
              <Card className="w-full max-w-sm" key={team.id}>
                <CardHeader>
                  <CardAction>
                    <Badge variant={roleVariant[team.currentUserRole]}>
                      {teamRoleLabels[team.currentUserRole]}
                    </Badge>
                  </CardAction>
                  <CardTitle>
                    <Link className="hover:underline" href={`/teams/${team.id}`}>
                      {team.name}
                    </Link>
                  </CardTitle>
                  <CardDescription className="line-clamp-3">
                    {team.description ?? "Sin descripción."}
                  </CardDescription>
                  <div className="flex items-center justify-between pt-2">
                    <span className="flex items-center gap-1 text-sm text-muted-foreground">
                      <HugeiconsIcon icon={UserGroupIcon} size={16} />
                      {team.memberCount} {team.memberCount === 1 ? "integrante" : "integrantes"}
                    </span>
                    <Button
                      size="sm"
                      variant="ghost"
                      render={
                        <Link href={`/teams/${team.id}`}>
                          Administrar
                          <HugeiconsIcon icon={ArrowRight01Icon} />
                        </Link>
                      }
                    />
                  </div>
                </CardHeader>
              </Card>
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
