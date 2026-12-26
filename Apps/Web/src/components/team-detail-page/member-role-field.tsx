"use client";

import { useRef, useState } from "react";
import { changeMemberRole } from "@/actions/teams-actions";
import ConfirmPopover from "@/components/confirm-popover";
import TeamRoleSelect from "@/components/teams-page/team-role-select";
import { toast } from "@/components/ui/toast";
import type { TeamMemberResponse } from "@/lib/api/teams";
import { teamRoleDescriptions, teamRoleLabels } from "@/lib/util/constants";

/** Cambia el rol de un integrante después de confirmarlo. */
export default function MemberRoleField({
  teamId,
  member,
  name,
  isCurrentUser,
  onChanged,
}: {
  teamId: string;
  member: TeamMemberResponse;
  name: string;
  isCurrentUser: boolean;
  onChanged: () => void;
}) {
  const triggerRef = useRef<HTMLButtonElement>(null);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [nextRole, setNextRole] = useState(member.role);

  return (
    <>
      <TeamRoleSelect
        triggerRef={triggerRef}
        className="w-32"
        aria-label={`Rol de ${name}`}
        value={confirmOpen ? nextRole : member.role}
        onChange={(role) => {
          if (role === member.role) return;
          setNextRole(role);
          setConfirmOpen(true);
        }}
      />
      <ConfirmPopover
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        anchor={triggerRef}
        align="start"
        variant="default"
        title={`¿Cambiar a ${teamRoleLabels[nextRole]}?`}
        description={
          isCurrentUser
            ? "Dejarás de ser administrador y no podrás recuperar el rol por tu cuenta."
            : `${name}: ${teamRoleDescriptions[nextRole]}`
        }
        confirmLabel="Cambiar rol"
        onConfirm={() => changeMemberRole(teamId, member.userId, nextRole)}
        onConfirmed={() => {
          toast.add({
            title: "Rol actualizado",
            description: `${name}: ${teamRoleLabels[nextRole]}`,
            type: "success",
          });
          onChanged();
        }}
      />
    </>
  );
}
