"use client";

import { useTransition } from "react";
import Link from "next/link";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { Activity01Icon, FilterIcon, RefreshIcon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { LocalDateTime } from "@/components/local-date-time";
import { PaginationControls } from "@/components/pagination-controls";
import { ActivityIcon } from "@/components/activity/activity-icon";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";
import {
  activityEventTypeLabels,
  type ActivityEventResponse,
  type GetActivityQuery,
} from "@/lib/api/activity";
import type { PagedResponse } from "@/lib/api/helper";

const typeOptions = Object.entries(activityEventTypeLabels).map(([value, label]) => ({
  value,
  label,
}));

const ALL = "all";

const allOption = { value: ALL, label: "Todos" };

export function ActivityFeed({
  feed,
  query,
  teams,
  projects,
}: {
  feed: PagedResponse<ActivityEventResponse>;
  query: GetActivityQuery;
  teams: TeamResponse[];
  projects: ProjectResponse[];
}) {
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();
  const [refreshing, startTransition] = useTransition();

  function updateParams(updates: Record<string, string | null>) {
    const params = new URLSearchParams(searchParams.toString());
    for (const [key, value] of Object.entries(updates)) {
      if (value === null || value === "") params.delete(key);
      else params.set(key, value);
    }
    const value = params.toString();
    router.replace(`${pathname}${value ? `?${value}` : ""}`, { scroll: false });
  }

  function changeTeam(teamId: string) {
    const normalizedTeamId = teamId === ALL ? "" : teamId;
    const selectedProject = projects.find((project) => project.id === query.ProjectId);
    const clearProject = normalizedTeamId && selectedProject?.teamId !== normalizedTeamId;
    updateParams({
      teamId: normalizedTeamId,
      projectId: clearProject ? null : (query.ProjectId ?? null),
      page: null,
    });
  }

  const projectOptions = projects.filter(
    (project) => !query.TeamId || project.teamId === query.TeamId,
  );
  const hasFilters = Boolean(query.TeamId || query.ProjectId || query.Type !== undefined);

  const teamOptions = [allOption, ...teams.map((team) => ({ value: team.id, label: team.name }))];
  const projectFilterOptions = [
    allOption,
    ...projectOptions.map((project) => ({ value: project.id, label: project.name })),
  ];
  const typeFilterOptions = [allOption, ...typeOptions];

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="flex flex-wrap items-end gap-2">
          <Field className="w-44">
            <FieldLabel htmlFor="activity-team">Equipo</FieldLabel>
            <Select
              items={teamOptions}
              value={query.TeamId ?? ALL}
              onValueChange={(value) => changeTeam(value ?? ALL)}
            >
              <SelectTrigger id="activity-team" className="w-full">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent alignItemWithTrigger>
                <SelectGroup>
                  {teamOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>

          <Field className="w-44">
            <FieldLabel htmlFor="activity-project">Proyecto</FieldLabel>
            <Select
              items={projectFilterOptions}
              value={query.ProjectId ?? ALL}
              onValueChange={(value) =>
                updateParams({ projectId: value === ALL ? null : (value ?? null), page: null })
              }
            >
              <SelectTrigger id="activity-project" className="w-full">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent alignItemWithTrigger>
                <SelectGroup>
                  {projectFilterOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>

          <Field className="w-44">
            <FieldLabel htmlFor="activity-type">Tipo</FieldLabel>
            <Select
              items={typeFilterOptions}
              value={query.Type ? String(query.Type) : ALL}
              onValueChange={(value) =>
                updateParams({ type: value === ALL ? null : (value ?? null), page: null })
              }
            >
              <SelectTrigger id="activity-type" className="w-full">
                <SelectValue placeholder="Todos" />
              </SelectTrigger>
              <SelectContent alignItemWithTrigger>
                <SelectGroup>
                  {typeFilterOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>

          {hasFilters && (
            <Button
              variant="ghost"
              onClick={() =>
                updateParams({ teamId: null, projectId: null, type: null, page: null })
              }
            >
              <HugeiconsIcon icon={FilterIcon} />
              Limpiar filtros
            </Button>
          )}
        </div>

        <div className="flex items-center gap-2">
          <span className="text-sm text-muted-foreground">
            {feed.totalCount} {feed.totalCount === 1 ? "evento" : "eventos"}
          </span>
          <Button
            variant="outline"
            onClick={() => startTransition(() => router.refresh())}
            disabled={refreshing}
          >
            {refreshing ? <Spinner /> : <HugeiconsIcon icon={RefreshIcon} />}
            Actualizar
          </Button>
        </div>
      </div>

      {feed.items.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={Activity01Icon} strokeWidth={2} />
            </EmptyMedia>
            <EmptyTitle>{hasFilters ? "Sin resultados" : "Sin actividad todavía"}</EmptyTitle>
            <EmptyDescription>
              {hasFilters
                ? "No hay eventos que coincidan con los filtros seleccionados."
                : "Cuando tú o tu equipo creen tareas o proyectos, la actividad aparecerá aquí."}
            </EmptyDescription>
          </EmptyHeader>
          {hasFilters && (
            <Button
              variant="outline"
              onClick={() =>
                updateParams({ teamId: null, projectId: null, type: null, page: null })
              }
            >
              Limpiar filtros
            </Button>
          )}
        </Empty>
      ) : (
        <>
          <ol className="flex flex-col gap-3" aria-label="Eventos de actividad">
            {feed.items.map((event) => (
              <li key={event.id} className="flex items-start gap-3 rounded-xl border p-3">
                <ActivityIcon type={event.type} />
                <div className="flex min-w-0 flex-1 flex-col gap-1">
                  <p className="text-sm">
                    <span className="font-medium">{event.actorName ?? "Usuario"}</span>{" "}
                    <span className="text-muted-foreground">{event.message}</span>
                  </p>
                  <div className="flex flex-wrap items-center gap-2">
                    <Badge variant="outline">{activityEventTypeLabels[event.type]}</Badge>
                    {event.teamId && event.teamName && (
                      <Badge variant="secondary" render={<Link href={`/teams/${event.teamId}`} />}>
                        {event.teamName}
                      </Badge>
                    )}
                    {event.projectId && event.projectName && (
                      <Badge
                        variant="secondary"
                        render={<Link href={`/projects/${event.projectId}?view=list`} />}
                      >
                        <span
                          className="size-2 shrink-0 rounded-full"
                          style={{ backgroundColor: event.projectColor || "#6366F1" }}
                        />
                        {event.projectName}
                      </Badge>
                    )}
                    <span className="text-xs text-muted-foreground">
                      <LocalDateTime value={event.createdAt} />
                    </span>
                  </div>
                </div>
              </li>
            ))}
          </ol>

          <PaginationControls
            page={feed.page}
            totalPages={feed.totalPages}
            onPageChange={(page) => updateParams({ page: String(page) })}
            label="Paginación de actividad"
          />
        </>
      )}
    </div>
  );
}
