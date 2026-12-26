"use client";

import FilterSelect, { ALL } from "@/components/filter-select";
import { ActivityEventType, type GetActivityQuery } from "@/lib/api/activity";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";
import { activityTypeLabels } from "@/lib/util/constants";

/** La API define estos tipos, pero todavía no registra eventos con ellos. */
const UNUSED_TYPES = [ActivityEventType.InvitationAccepted, ActivityEventType.MentionCreated];

const typeOptions = [
  { value: ALL, label: "Todos" },
  ...Object.entries(activityTypeLabels)
    .filter(([value]) => !UNUSED_TYPES.includes(Number(value)))
    .map(([value, label]) => ({ value, label })),
];

export default function ActivityFilters({
  query,
  teams,
  projects,
  onChange,
}: {
  query: GetActivityQuery;
  teams: TeamResponse[];
  projects: ProjectResponse[];
  onChange: (filters: Pick<GetActivityQuery, "TeamId" | "ProjectId" | "Type">) => void;
}) {
  const { TeamId, ProjectId, Type } = query;
  const teamOptions = [
    { value: ALL, label: "Todos" },
    ...teams.map((team) => ({ value: team.id, label: team.name })),
  ];
  const projectOptions = [
    { value: ALL, label: "Todos" },
    ...projects
      .filter((project) => !TeamId || project.teamId === TeamId)
      .map((project) => ({
        value: project.id,
        label: project.name,
        color: project.color,
        hint: TeamId ? undefined : (project.teamName ?? undefined),
      })),
  ];

  function changeTeam(value: string) {
    const nextTeam = value === ALL ? undefined : value;
    const project = projects.find((item) => item.id === ProjectId);
    const keepProject = !nextTeam || project?.teamId === nextTeam;
    onChange({ TeamId: nextTeam, ProjectId: keepProject ? ProjectId : undefined, Type });
  }

  return (
    <div className="grid grid-cols-2 gap-2 md:flex md:flex-wrap">
      <FilterSelect
        id="activity-team"
        label="Equipo"
        options={teamOptions}
        value={TeamId ?? ALL}
        onChange={changeTeam}
      />
      <FilterSelect
        id="activity-project"
        label="Proyecto"
        options={projectOptions}
        value={ProjectId ?? ALL}
        onChange={(value) => onChange({ ...query, ProjectId: value === ALL ? undefined : value })}
      />
      <FilterSelect
        id="activity-type"
        label="Tipo"
        options={typeOptions}
        value={Type === undefined ? ALL : String(Type)}
        onChange={(value) =>
          onChange({ ...query, Type: value === ALL ? undefined : Number(value) })
        }
      />
    </div>
  );
}
