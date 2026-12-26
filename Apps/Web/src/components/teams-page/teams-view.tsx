"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import type { ActionResult } from "@/lib/api/action-result";
import type { TeamInvitationResponse, TeamResponse } from "@/lib/api/teams";
import MyInvitations from "./my-invitations";
import TeamCard from "./team-card";
import TeamFormDrawer from "./team-form-drawer";
import TeamsEmpty from "./teams-empty";

export default function TeamsView({
  teams,
  invitations,
}: {
  teams: TeamResponse[];
  invitations: ActionResult<TeamInvitationResponse[]>;
}) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);
  const [editingTeam, setEditingTeam] = useState<TeamResponse | null>(null);

  function openForm(team: TeamResponse | null) {
    setEditingTeam(team);
    setFormOpen(true);
  }

  function reload() {
    startTransition(() => router.refresh());
  }

  return (
    <div aria-busy={isPending} className="flex flex-1 flex-col">
      <MyInvitations invitations={invitations} onAnswered={reload} />

      <section aria-label="Lista de equipos" className="flex flex-1 flex-col">
        <div className="flex justify-end py-3">
          <Button onClick={() => openForm(null)}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Crear equipo
          </Button>
        </div>
        {teams.length === 0 ? (
          <TeamsEmpty onCreate={() => openForm(null)} />
        ) : (
          <ul className="grid gap-4 p-px sm:grid-cols-2 xl:grid-cols-3">
            {teams.map((team) => (
              <li key={team.id}>
                <TeamCard team={team} onEdit={openForm} onDeleted={reload} />
              </li>
            ))}
          </ul>
        )}
      </section>

      <TeamFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        team={editingTeam}
        onSaved={reload}
      />
    </div>
  );
}
