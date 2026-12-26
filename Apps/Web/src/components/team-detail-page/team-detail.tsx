"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import TeamFormDrawer from "@/components/teams-page/team-form-drawer";
import type { ActionResult } from "@/lib/api/action-result";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TeamInvitationResponse, TeamMemberResponse, TeamResponse } from "@/lib/api/teams";
import TeamHeader from "./team-header";
import TeamInvitations from "./team-invitations";
import TeamMembers from "./team-members";
import TeamProjects from "./team-projects";

export default function TeamDetail({
  team,
  projects,
  members,
  invitations,
  currentUserId,
}: {
  team: TeamResponse;
  projects: ActionResult<ProjectResponse[]>;
  members: TeamMemberResponse[];
  /** `null` si la persona no administra el equipo. */
  invitations: TeamInvitationResponse[] | null;
  currentUserId: string;
}) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);

  function reload() {
    startTransition(() => router.refresh());
  }

  function leave() {
    startTransition(() => {
      router.replace("/teams");
      router.refresh();
    });
  }

  return (
    <div aria-busy={isPending} className="flex flex-col gap-6">
      <TeamHeader team={team} onEdit={() => setFormOpen(true)} onDeleted={leave} />
      <TeamProjects team={team} projects={projects} onChanged={reload} />
      <TeamMembers
        team={team}
        members={members}
        currentUserId={currentUserId}
        onChanged={reload}
        onLeft={leave}
      />
      {invitations && (
        <TeamInvitations teamId={team.id} invitations={invitations} onChanged={reload} />
      )}
      <TeamFormDrawer open={formOpen} onOpenChange={setFormOpen} team={team} onSaved={reload} />
    </div>
  );
}
