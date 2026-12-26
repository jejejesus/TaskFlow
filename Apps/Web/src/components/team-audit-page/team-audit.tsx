"use client";

import { useEffect, useState, useTransition } from "react";
import Link from "next/link";
import { HugeiconsIcon } from "@hugeicons/react";
import { ArrowLeft01Icon } from "@hugeicons/core-free-icons";
import { listTeamAudit } from "@/actions/teams-actions";
import PageNavigation from "@/components/page-navigation";
import type { AuditLogResponse, GetAuditLogsQuery, PagedResponse } from "@/lib/api/audit";
import type { TeamMemberResponse, TeamResponse } from "@/lib/api/teams";
import AuditFilters from "./audit-filters";
import { AuditEmpty, AuditError, AuditLoading } from "./audit-states";
import AuditTable from "./audit-table";

export default function TeamAudit({
  team,
  members,
}: {
  team: TeamResponse;
  members: TeamMemberResponse[];
}) {
  const [query, setQuery] = useState<GetAuditLogsQuery>({ Page: 1 });
  const [result, setResult] = useState<PagedResponse<AuditLogResponse> | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [isPending, startTransition] = useTransition();
  // Incluye a quienes ya no están en el equipo conforme aparecen en los registros.
  const [people, setPeople] = useState<Record<string, string>>(() =>
    Object.fromEntries(
      members.map((member) => [member.userId, member.fullName?.trim() || member.email]),
    ),
  );

  const hasFilters = Boolean(query.Action || query.ActorUserId || query.From || query.To);

  useEffect(() => {
    let ignore = false;

    startTransition(async () => {
      const response = await listTeamAudit(team.id, query).catch(() => null);
      if (ignore) return;

      startTransition(() => {
        if (!response?.ok) {
          setError(response?.error ?? "No se pudo conectar con el servidor.");
          return;
        }
        setError(null);
        setResult(response.data);
        setPeople((current) => ({
          ...Object.fromEntries(
            response.data.items.map((entry) => [entry.actorUserId, entry.actorName ?? "Usuario"]),
          ),
          ...current,
        }));
      });
    });

    return () => {
      ignore = true;
    };
  }, [team.id, query, reloadKey]);

  return (
    <div aria-busy={isPending} className="flex flex-1 flex-col gap-4">
      <header className="flex flex-col gap-2">
        <Link
          href={`/teams/${team.id}`}
          className="flex w-fit items-center gap-1 text-sm text-muted-foreground hover:text-foreground hover:underline"
        >
          <HugeiconsIcon icon={ArrowLeft01Icon} size={16} strokeWidth={2} />
          <span className="wrap-anywhere">{team.name}</span>
        </Link>
        <h1 className="text-2xl font-semibold tracking-tight">Auditoría</h1>
      </header>

      <AuditFilters
        query={query}
        people={people}
        onChange={(filters) => setQuery((current) => ({ ...current, ...filters, Page: 1 }))}
      />

      {error ? (
        <AuditError message={error} onRetry={() => setReloadKey((current) => current + 1)} />
      ) : result === null ? (
        <AuditLoading />
      ) : result.items.length === 0 ? (
        <AuditEmpty onClear={hasFilters ? () => setQuery({ Page: 1 }) : undefined} />
      ) : (
        <>
          <AuditTable entries={result.items} />
          <PageNavigation
            result={result}
            singular="registro"
            plural="registros"
            disabled={isPending}
            onPageChange={(Page) => setQuery((current) => ({ ...current, Page }))}
          />
        </>
      )}
    </div>
  );
}
