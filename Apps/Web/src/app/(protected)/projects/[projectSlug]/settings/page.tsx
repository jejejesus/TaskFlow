import { Suspense } from "react";
import { notFound } from "next/navigation";
import { Settings02Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { serverProjects, serverTeams } from "@/lib/api/server";
import { ApiError } from "@/lib/api/helper";
import { DataError } from "@/components/data-error";
import { ProjectSettings } from "@/components/project-settings-page/project-settings";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import type { TeamMemberResponse } from "@/lib/api/teams";

type Props = { params: Promise<{ projectSlug: string }> };

async function ProjectSettingsData({ params }: Props) {
  const { projectSlug } = await params;

  let project;
  try {
    project = await serverProjects.get(projectSlug);
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) notFound();
    if (error instanceof ApiError && error.status === 403) notFound();
    return <DataError error={error} title="Error al cargar el proyecto" />;
  }

  let settings;
  let components;
  let versions;
  try {
    [settings, components, versions] = await Promise.all([
      serverProjects.settings(project.id),
      serverProjects.components(project.id),
      serverProjects.versions(project.id),
    ]);
  } catch (error) {
    return <DataError error={error} title="Error al cargar la configuración" />;
  }

  let members: TeamMemberResponse[] = [];
  if (project.teamId) {
    try {
      members = await serverTeams.members(project.teamId);
    } catch (error) {
      return <DataError error={error} title="Error al cargar los integrantes del equipo" />;
    }
  }

  return (
    <ProjectSettings
      project={project}
      settings={settings}
      components={components}
      versions={versions}
      members={members}
    />
  );
}

export default function Page(props: Props) {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Settings02Icon} size={30} />
          Configuración del proyecto
        </h1>
        <p className="text-muted-foreground">
          Administra las funciones, el responsable, los componentes y las versiones del proyecto.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando configuración...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <ProjectSettingsData {...props} />
      </Suspense>
    </main>
  );
}
