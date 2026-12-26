import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon, Audit01Icon } from "@hugeicons/core-free-icons";
import TeamActions from "@/components/teams-page/team-actions";
import TeamMemberCount from "@/components/teams-page/team-member-count";
import TeamRoleBadge from "@/components/teams-page/team-role-badge";
import { buttonVariants } from "@/components/ui/button";
import { TeamRole, type TeamResponse } from "@/lib/api/teams";

export default function TeamHeader({
  team,
  onEdit,
  onDeleted,
}: {
  team: TeamResponse;
  onEdit: () => void;
  onDeleted: () => void;
}) {
  return (
    <header className="flex flex-col gap-2">
      <Link
        href="/teams"
        className="flex w-fit items-center gap-1 text-sm text-muted-foreground hover:text-foreground hover:underline"
      >
        <HugeiconsIcon icon={ArrowLeft01Icon} size={16} strokeWidth={2} />
        Equipos
      </Link>
      <div className="flex items-start gap-3">
        <h1 className="min-w-0 text-2xl font-semibold tracking-tight wrap-anywhere">{team.name}</h1>
        {team.currentUserRole === TeamRole.Admin && (
          <TeamActions team={team} onEdit={onEdit} onDeleted={onDeleted} />
        )}
      </div>
      <p className="max-w-3xl text-sm wrap-anywhere whitespace-pre-line text-muted-foreground">
        {team.description || "Sin descripción"}
      </p>
      <div className="flex flex-wrap items-center gap-2">
        <TeamRoleBadge role={team.currentUserRole} />
        <TeamMemberCount count={team.memberCount} />
        {team.currentUserRole === TeamRole.Admin && (
          <Link
            href={`/teams/${team.id}/audit`}
            className={buttonVariants({ variant: "outline", className: "ml-auto" })}
          >
            <HugeiconsIcon icon={Audit01Icon} strokeWidth={2} data-icon="inline-start" />
            Auditoría
          </Link>
        )}
      </div>
    </header>
  );
}
