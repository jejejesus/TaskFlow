"use client";

import { useTransition } from "react";
import { usePathname, useRouter } from "next/navigation";
import PageNavigation from "@/components/page-navigation";
import type { ActivityEventResponse, GetActivityQuery } from "@/lib/api/activity";
import type { PagedResponse } from "@/lib/api/helper";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";
import ActivityEmpty from "./activity-empty";
import ActivityFilters from "./activity-filters";
import ActivityItem from "./activity-item";

/** Los filtros y la página viven en la URL; el servidor vuelve a pedir la lista al cambiarlos. */
export default function ActivityView({
  query,
  result,
  teams,
  projects,
}: {
  query: GetActivityQuery;
  result: PagedResponse<ActivityEventResponse>;
  teams: TeamResponse[];
  projects: ProjectResponse[];
}) {
  const router = useRouter();
  const pathname = usePathname();
  const [isPending, startTransition] = useTransition();
  const hasFilters = Boolean(query.TeamId || query.ProjectId || query.Type);

  function navigate({ TeamId, ProjectId, Type, Page = 1 }: GetActivityQuery) {
    const params = new URLSearchParams();
    if (TeamId) params.set("team", TeamId);
    if (ProjectId) params.set("project", ProjectId);
    if (Type !== undefined) params.set("type", String(Type));
    if (Page > 1) params.set("page", String(Page));
    const search = params.toString();
    startTransition(() => router.replace(search ? `${pathname}?${search}` : pathname));
  }

  return (
    <div aria-busy={isPending} className="flex flex-1 flex-col gap-4 pt-3">
      <ActivityFilters
        query={query}
        teams={teams}
        projects={projects}
        onChange={(filters) => navigate({ ...filters, Page: 1 })}
      />

      {result.items.length === 0 ? (
        <ActivityEmpty onClear={hasFilters ? () => navigate({}) : undefined} />
      ) : (
        <>
          <ul className="flex flex-col gap-2">
            {result.items.map((event) => (
              <li key={event.id}>
                <ActivityItem event={event} />
              </li>
            ))}
          </ul>
          <PageNavigation
            result={result}
            singular="evento"
            plural="eventos"
            disabled={isPending}
            onPageChange={(Page) => navigate({ ...query, Page })}
          />
        </>
      )}
    </div>
  );
}
