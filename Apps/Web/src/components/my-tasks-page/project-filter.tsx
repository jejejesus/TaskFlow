"use client";

import { useState, useTransition } from "react";
import { listProjectsForFilter } from "@/actions/tasks-actions";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import type { ProjectResponse } from "@/lib/api/projects";

const ALL_VALUE = "all";

export default function ProjectFilter({
  value,
  onValueChange,
}: {
  value: string | undefined;
  onValueChange: (projectId: string | undefined) => void;
}) {
  const [projects, setProjects] = useState<ProjectResponse[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isPending, startTransition] = useTransition();

  // Se piden al abrir para incluir los proyectos nuevos y reintentar si la carga anterior falló.
  function loadProjects() {
    startTransition(async () => {
      const response = await listProjectsForFilter().catch(() => null);
      if (response?.ok) {
        setProjects(response.data);
        setError(null);
      } else {
        setError(response?.error ?? "No se pudo conectar con el servidor.");
      }
    });
  }

  return (
    <Field className="w-full min-w-0 max-md:col-span-2 md:max-w-48">
      <FieldLabel htmlFor="project-filter">Proyecto</FieldLabel>
      <Select
        value={value ?? ALL_VALUE}
        onValueChange={(next) => onValueChange(!next || next === ALL_VALUE ? undefined : next)}
        onOpenChange={(open) => {
          if (open) loadProjects();
        }}
      >
        <SelectTrigger id="project-filter" className="w-full">
          <SelectValue>
            {(selected: string) => {
              if (selected === ALL_VALUE) return "Todos";
              const project = projects?.find((item) => item.id === selected);
              return project ? <ProjectOption project={project} /> : "Proyecto no disponible";
            }}
          </SelectValue>
        </SelectTrigger>
        <SelectContent alignItemWithTrigger={false} align="start" className="w-auto max-w-72">
          <SelectGroup>
            <SelectItem value={ALL_VALUE}>Todos</SelectItem>
            {projects?.map((project) => (
              <SelectItem key={project.id} value={project.id}>
                <ProjectOption project={project} showTeam />
              </SelectItem>
            ))}
          </SelectGroup>
          {isPending && projects === null && (
            <p role="status" className="flex items-center gap-2 px-3 py-2 text-muted-foreground">
              <Spinner />
              Cargando proyectos...
            </p>
          )}
        </SelectContent>
      </Select>
      {error && <FieldError>No se pudieron cargar los proyectos. {error}</FieldError>}
    </Field>
  );
}

function ProjectOption({
  project,
  showTeam = false,
}: {
  project: ProjectResponse;
  showTeam?: boolean;
}) {
  return (
    <span className="flex max-w-60 min-w-0 items-center gap-2">
      <span className="size-2 shrink-0 rounded-full" style={{ backgroundColor: project.color }} />
      <span className="truncate">{project.name}</span>
      {showTeam && project.teamName && (
        <span className="truncate text-muted-foreground">{project.teamName}</span>
      )}
    </span>
  );
}
