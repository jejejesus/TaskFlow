"use client";

import { useEffect, useState } from "react";
import { listTeamsForNewProject } from "@/actions/projects-actions";
import { Field, FieldDescription, FieldError, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";

const PERSONAL = "personal";

/** Equipo del proyecto. Solo se elige al crearlo, porque la API no permite cambiarlo después. */
export default function ProjectTeamField({
  project,
  defaultTeam,
  value,
  onChange,
  disabled,
}: {
  project: ProjectResponse | null;
  defaultTeam: Pick<TeamResponse, "id" | "name"> | null;
  value: string | null;
  onChange: (teamId: string | null) => void;
  disabled: boolean;
}) {
  const isEditing = project !== null;
  const [teams, setTeams] = useState<TeamResponse[]>([]);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (isEditing) return;
    let ignore = false;

    void listTeamsForNewProject()
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        if (result.ok) setTeams(result.data);
        else setError(result.error);
      });

    return () => {
      ignore = true;
    };
  }, [isEditing]);

  const options = [
    { value: PERSONAL, label: "Personal" },
    ...teams.map((team) => ({ value: team.id, label: team.name })),
  ];
  if (project?.teamId) {
    options.push({ value: project.teamId, label: project.teamName ?? "Equipo actual" });
  }
  // Conserva el equipo predeterminado mientras carga la lista, o si no se pudo cargar.
  if (!project && defaultTeam && !teams.some((team) => team.id === defaultTeam.id)) {
    options.push({ value: defaultTeam.id, label: defaultTeam.name });
  }

  return (
    <Field>
      <FieldLabel htmlFor="project-team">Equipo</FieldLabel>
      <Select
        items={options}
        value={value ?? PERSONAL}
        onValueChange={(next) => onChange(next === PERSONAL ? null : next)}
        disabled={disabled || isEditing}
      >
        <SelectTrigger id="project-team" className="w-full">
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          <SelectGroup>
            {options.map((option) => (
              <SelectItem key={option.value} value={option.value}>
                <span className="pr-6 wrap-anywhere whitespace-normal">{option.label}</span>
              </SelectItem>
            ))}
          </SelectGroup>
        </SelectContent>
      </Select>
      <FieldDescription>
        {isEditing
          ? "El equipo no se puede cambiar después de crear el proyecto."
          : "Elige Personal si solo tú lo usarás."}
      </FieldDescription>
      {error && <FieldError>No se pudieron cargar los equipos. {error}</FieldError>}
    </Field>
  );
}
