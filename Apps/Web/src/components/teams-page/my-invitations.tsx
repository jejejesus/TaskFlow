import type { ActionResult } from "@/lib/api/action-result";
import type { TeamInvitationResponse } from "@/lib/api/teams";
import MyInvitationCard from "./my-invitation-card";

/** Invitaciones pendientes de la persona; no ocupa espacio si no hay ninguna. */
export default function MyInvitations({
  invitations,
  onAnswered,
}: {
  invitations: ActionResult<TeamInvitationResponse[]>;
  onAnswered: () => void;
}) {
  if (!invitations.ok) {
    return (
      <p role="alert" className="pt-3 text-sm text-destructive">
        No se pudieron cargar tus invitaciones. {invitations.error}
      </p>
    );
  }
  if (invitations.data.length === 0) return null;

  return (
    <section aria-labelledby="my-invitations-title" className="pt-3">
      <h2 id="my-invitations-title" className="pb-2 text-sm font-medium">
        Invitaciones pendientes
      </h2>
      <ul className="grid gap-4 p-px sm:grid-cols-2 xl:grid-cols-3">
        {invitations.data.map((invitation) => (
          <li key={invitation.id}>
            <MyInvitationCard invitation={invitation} onAnswered={onAnswered} />
          </li>
        ))}
      </ul>
    </section>
  );
}
