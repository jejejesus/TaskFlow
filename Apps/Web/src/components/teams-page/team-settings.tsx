"use client";

import { SubmitEvent, useState } from "react";
import { useRouter } from "next/navigation";
import {
  ArrowLeft01Icon,
  ArrowRight01Icon,
  ChartGanttIcon,
  Delete02Icon,
  Edit03Icon,
  Mail01Icon,
  MoreVerticalIcon,
  UserAdd01Icon,
  UserGroupIcon,
  UserRemove01Icon,
  ViewIcon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import Link from "next/link";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  Card,
  CardAction,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import TeamFormDialog, { DeleteTeamDialog } from "@/components/teams-page/team-form";
import {
  deleteTeamAction,
  inviteMemberAction,
  removeMemberAction,
  revokeInvitationAction,
  updateMemberRoleAction,
} from "@/actions/team-actions";
import {
  TeamInvitationStatus,
  TeamRole,
  teamInvitationStatusLabels,
  teamRoleLabels,
  type TeamInvitationResponse,
  type TeamMemberResponse,
  type TeamResponse,
} from "@/lib/api/teams";
import type { ProjectResponse } from "@/lib/api/projects";

const roleOptions = [
  { value: String(TeamRole.Admin), label: teamRoleLabels[TeamRole.Admin] },
  { value: String(TeamRole.Member), label: teamRoleLabels[TeamRole.Member] },
  { value: String(TeamRole.Viewer), label: teamRoleLabels[TeamRole.Viewer] },
];

const roleVariant = {
  [TeamRole.Admin]: "default",
  [TeamRole.Member]: "secondary",
  [TeamRole.Viewer]: "outline",
} as const;

export function TeamSettings({
  team,
  members,
  invitations,
  projects,
  currentUserId,
}: {
  team: TeamResponse;
  members: TeamMemberResponse[];
  invitations: TeamInvitationResponse[];
  projects: ProjectResponse[];
  currentUserId: string;
}) {
  const router = useRouter();
  const isAdmin = team.currentUserRole === TeamRole.Admin;
  const [editOpen, setEditOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  async function confirmDelete() {
    if (deleting) return;
    setDeleting(true);
    setDeleteError(null);
    try {
      const result = await deleteTeamAction(team.id);
      if (!result.success) {
        setDeleteError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({ title: "Equipo eliminado", type: "success" });
      router.push("/teams");
      router.refresh();
    } catch {
      setDeleteError("No se pudo eliminar el equipo.");
    } finally {
      setDeleting(false);
    }
  }

  return (
    <div className="flex flex-col gap-6">
      <div>
        <Button variant="ghost" size="sm" render={<Link href="/teams" />}>
          <HugeiconsIcon icon={ArrowLeft01Icon} />
          Volver a equipos
        </Button>
      </div>

      <Card>
        <CardHeader>
          {isAdmin && (
            <CardAction className="flex gap-2">
              <Button variant="secondary" onClick={() => setEditOpen(true)}>
                <HugeiconsIcon icon={Edit03Icon} />
                Editar
              </Button>
              <Button
                variant="destructive"
                size="icon"
                aria-label="Eliminar equipo"
                onClick={() => {
                  setDeleteError(null);
                  setExpired(false);
                  setDeleteOpen(true);
                }}
              >
                <HugeiconsIcon icon={Delete02Icon} />
              </Button>
            </CardAction>
          )}
          <CardTitle className="flex flex-wrap items-center gap-2">
            {team.name}
            <Badge variant={roleVariant[team.currentUserRole]}>
              {teamRoleLabels[team.currentUserRole]}
            </Badge>
          </CardTitle>
          <CardDescription>{team.description ?? "Sin descripción."}</CardDescription>
          <p className="flex items-center gap-1 text-sm text-muted-foreground">
            <HugeiconsIcon icon={UserGroupIcon} size={16} />
            {team.memberCount} {team.memberCount === 1 ? "integrante" : "integrantes"}
          </p>
        </CardHeader>
      </Card>

      <TeamFormDialog
        open={editOpen}
        onOpenChange={setEditOpen}
        team={team}
        onSaved={() => router.refresh()}
      />
      <DeleteTeamDialog
        team={deleteOpen ? team : null}
        onOpenChange={setDeleteOpen}
        onConfirm={confirmDelete}
        deleting={deleting}
        error={deleteError}
        expired={expired}
      />

      <Tabs defaultValue="projects" className="gap-4">
        <TabsList>
          <TabsTrigger value="projects">Proyectos</TabsTrigger>
          <TabsTrigger value="members">Integrantes</TabsTrigger>
          {isAdmin && <TabsTrigger value="invitations">Invitaciones</TabsTrigger>}
        </TabsList>

        <TabsContent value="projects">
          <TeamProjects projects={projects} />
        </TabsContent>

        <TabsContent value="members">
          <MembersTable
            team={team}
            members={members}
            currentUserId={currentUserId}
            isAdmin={isAdmin}
            onChanged={() => router.refresh()}
          />
        </TabsContent>

        {isAdmin && (
          <TabsContent value="invitations">
            <InvitationsSection
              teamId={team.id}
              invitations={invitations}
              onChanged={() => router.refresh()}
            />
          </TabsContent>
        )}
      </Tabs>
    </div>
  );
}

function TeamProjects({ projects }: { projects: ProjectResponse[] }) {
  if (projects.length === 0) {
    return (
      <Empty>
        <EmptyHeader>
          <EmptyMedia variant="icon">
            <HugeiconsIcon icon={ChartGanttIcon} strokeWidth={2} />
          </EmptyMedia>
          <EmptyTitle>Este equipo aún no tiene proyectos</EmptyTitle>
          <EmptyDescription>
            Los proyectos que se creen para este equipo aparecerán aquí.
          </EmptyDescription>
        </EmptyHeader>
      </Empty>
    );
  }

  return (
    <div className="flex flex-wrap gap-3">
      {projects.map((project) => (
        <Card
          className="border-t-3 w-sm h-30"
          style={{ borderTopColor: project.color || "#6366F1" }}
          key={project.id}
        >
          <CardHeader>
            <CardTitle>
              <Link className="hover:underline" href={`/projects/${project.id}?view=kanban`}>
                {project.name}
              </Link>
              {project.teamName && (
                <Badge variant="outline" className="ml-2 align-middle">
                  {project.teamName}
                </Badge>
              )}
            </CardTitle>
            <CardDescription className="line-clamp-3">{project.description}</CardDescription>
          </CardHeader>
        </Card>
      ))}
    </div>
  );
}

function MembersTable({
  team,
  members,
  currentUserId,
  isAdmin,
  onChanged,
}: {
  team: TeamResponse;
  members: TeamMemberResponse[];
  currentUserId: string;
  isAdmin: boolean;
  onChanged: () => void;
}) {
  const [busyUserId, setBusyUserId] = useState<string | null>(null);

  async function changeRole(member: TeamMemberResponse, role: TeamRole) {
    if (busyUserId) return;
    setBusyUserId(member.userId);
    try {
      const result = await updateMemberRoleAction(team.id, member.userId, role);
      if (!result.success) {
        toast.add({ title: "No se pudo cambiar el rol", description: result.error });
        return;
      }
      toast.add({
        title: "Rol actualizado",
        description: `${member.fullName ?? member.email}: ${teamRoleLabels[role]}`,
        type: "success",
      });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo cambiar el rol" });
    } finally {
      setBusyUserId(null);
    }
  }

  async function remove(member: TeamMemberResponse) {
    if (busyUserId) return;
    setBusyUserId(member.userId);
    try {
      const result = await removeMemberAction(team.id, member.userId);
      if (!result.success) {
        toast.add({ title: "No se pudo quitar al integrante", description: result.error });
        return;
      }
      toast.add({
        title: "Integrante eliminado",
        description: member.fullName ?? member.email,
        type: "success",
      });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo quitar al integrante" });
    } finally {
      setBusyUserId(null);
    }
  }

  if (members.length === 0) {
    return <p className="text-sm text-muted-foreground">El equipo aún no tiene integrantes.</p>;
  }

  return (
    <div className="rounded-xl border">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Integrante</TableHead>
            <TableHead>Rol</TableHead>
            <TableHead className="text-right">Acciones</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {members.map((member) => {
            const isOwner = member.userId === team.ownerId;
            const isSelf = member.userId === currentUserId;
            const busy = busyUserId === member.userId;
            return (
              <TableRow key={member.userId}>
                <TableCell>
                  <div className="flex items-center gap-2">
                    <Avatar size="sm">
                      {member.profilePhotoUrl && (
                        <AvatarImage src={member.profilePhotoUrl} alt="" />
                      )}
                      <AvatarFallback>
                        {(member.fullName ?? member.email).slice(0, 2).toUpperCase()}
                      </AvatarFallback>
                    </Avatar>
                    <div className="flex flex-col">
                      <span className="font-medium">
                        {member.fullName ?? member.email}
                        {isSelf && <span className="text-muted-foreground"> (tú)</span>}
                      </span>
                      <span className="text-xs text-muted-foreground">{member.email}</span>
                    </div>
                  </div>
                </TableCell>
                <TableCell>
                  {isAdmin ? (
                    <div className="flex items-center gap-2">
                      <Select
                        items={roleOptions}
                        value={String(member.role)}
                        onValueChange={(value) => {
                          const role = Number(value) as TeamRole;
                          if (role !== member.role) changeRole(member, role);
                        }}
                        disabled={busy || isOwner}
                      >
                        <SelectTrigger size="sm" aria-label={`Rol de ${member.email}`}>
                          <SelectValue />
                        </SelectTrigger>
                        <SelectContent alignItemWithTrigger>
                          <SelectGroup>
                            {roleOptions.map((option) => (
                              <SelectItem key={option.value} value={option.value}>
                                {option.label}
                              </SelectItem>
                            ))}
                          </SelectGroup>
                        </SelectContent>
                      </Select>
                      {isOwner && (
                        <Badge
                          variant="outline"
                          title="El propietario debe conservar el rol de administrador"
                        >
                          Propietario
                        </Badge>
                      )}
                    </div>
                  ) : (
                    <Badge variant={roleVariant[member.role]}>{teamRoleLabels[member.role]}</Badge>
                  )}
                </TableCell>
                <TableCell className="text-right">
                  {isAdmin && !isOwner && (
                    <Button
                      variant="ghost"
                      size="icon"
                      aria-label={`Quitar a ${member.email}`}
                      disabled={busy}
                      onClick={() => remove(member)}
                    >
                      {busy ? <Spinner /> : <HugeiconsIcon icon={UserRemove01Icon} />}
                    </Button>
                  )}
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </div>
  );
}

function InvitationsSection({
  teamId,
  invitations,
  onChanged,
}: {
  teamId: string;
  invitations: TeamInvitationResponse[];
  onChanged: () => void;
}) {
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<TeamRole>(TeamRole.Member);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);
  const [busyInvitation, setBusyInvitation] = useState<string | null>(null);

  async function handleInvite(e: SubmitEvent<HTMLFormElement>) {
    e.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setError(null);
    try {
      const result = await inviteMemberAction(teamId, { email, role });
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: "Invitación enviada",
        description: result.data.email,
        type: "success",
      });
      setEmail("");
      setRole(TeamRole.Member);
      onChanged();
    } catch {
      setError("No se pudo enviar la invitación.");
    } finally {
      setSubmitting(false);
    }
  }

  async function revoke(invitation: TeamInvitationResponse) {
    if (busyInvitation) return;
    setBusyInvitation(invitation.id);
    try {
      const result = await revokeInvitationAction(teamId, invitation.id);
      if (!result.success) {
        toast.add({ title: "No se pudo revocar la invitación", description: result.error });
        return;
      }
      toast.add({ title: "Invitación revocada", description: invitation.email, type: "success" });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo revocar la invitación" });
    } finally {
      setBusyInvitation(null);
    }
  }

  return (
    <div className="flex flex-col gap-6">
      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2 text-base">
            <HugeiconsIcon icon={UserAdd01Icon} />
            Invitar integrante
          </CardTitle>
          <CardDescription>
            Envía una invitación por correo. La persona podrá aceptarla o rechazarla.
          </CardDescription>
        </CardHeader>
        <form onSubmit={handleInvite} aria-label="Invitar integrante" className="px-4">
          {error && (
            <p role="alert" className="mb-3 text-sm text-destructive">
              {error}
            </p>
          )}
          {expired && (
            <p role="alert" className="mb-3 text-sm text-destructive">
              Tu sesión ha expirado. Vuelve a iniciar sesión.
            </p>
          )}
          <FieldGroup className="sm:flex-row sm:items-end">
            <Field className="flex-1">
              <FieldLabel htmlFor="invite-email">
                Correo <span className="text-destructive">*</span>
              </FieldLabel>
              <Input
                id="invite-email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="persona@ejemplo.com"
                required
                maxLength={254}
                disabled={submitting}
              />
            </Field>
            <Field className="sm:w-48">
              <FieldLabel htmlFor="invite-role">Rol</FieldLabel>
              <Select
                items={roleOptions}
                value={String(role)}
                onValueChange={(value) => setRole(Number(value) as TeamRole)}
                disabled={submitting}
              >
                <SelectTrigger id="invite-role" className="w-full">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent alignItemWithTrigger>
                  <SelectGroup>
                    {roleOptions.map((option) => (
                      <SelectItem key={option.value} value={option.value}>
                        {option.label}
                      </SelectItem>
                    ))}
                  </SelectGroup>
                </SelectContent>
              </Select>
            </Field>
            <Button type="submit" disabled={submitting || !email.trim()}>
              {submitting ? (
                <>
                  <Spinner />
                  Enviando
                </>
              ) : (
                <>
                  <HugeiconsIcon icon={Mail01Icon} />
                  Invitar
                </>
              )}
            </Button>
          </FieldGroup>
        </form>
      </Card>

      <section aria-labelledby="invitation-list" className="flex flex-col gap-3">
        <h3 id="invitation-list" className="text-base font-semibold">
          Invitaciones del equipo
        </h3>
        {invitations.length === 0 ? (
          <p className="text-sm text-muted-foreground">Todavía no hay invitaciones.</p>
        ) : (
          <div className="flex flex-col gap-2">
            {invitations.map((invitation) => {
              const pending = invitation.status === TeamInvitationStatus.Pending;
              const busy = busyInvitation === invitation.id;
              return (
                <div
                  className="flex flex-wrap items-center justify-between gap-3 rounded-lg border px-3 py-2"
                  key={invitation.id}
                >
                  <div className="flex flex-col">
                    <span className="font-medium">{invitation.email}</span>
                    <span className="text-xs text-muted-foreground">
                      {teamRoleLabels[invitation.role]}
                      {invitation.invitedByName
                        ? ` · invitado por ${invitation.invitedByName}`
                        : ""}
                    </span>
                  </div>
                  <div className="flex items-center gap-2">
                    <Badge variant={pending ? "secondary" : "outline"}>
                      {teamInvitationStatusLabels[invitation.status]}
                    </Badge>
                    {pending && (
                      <Button
                        variant="ghost"
                        size="sm"
                        disabled={busy}
                        onClick={() => revoke(invitation)}
                      >
                        {busy ? <Spinner /> : <HugeiconsIcon icon={Delete02Icon} />}
                        Revocar
                      </Button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </section>
    </div>
  );
}
