"use client";

import { useState, useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, FolderIcon, MoreHorizontalCircle01Icon } from "@hugeicons/core-free-icons";
import ProjectActions from "@/components/projects-page/project-actions";
import ProjectFormDrawer from "@/components/projects-page/project-form-drawer";
import {
  SidebarGroup,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuAction,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import type { ActionResult } from "@/lib/api/action-result";
import { ProjectLifecycleStatus, type ProjectResponse } from "@/lib/api/projects";
import { canEditTeamContent, getNewProjectTeam, type Workspace } from "@/lib/api/teams";

/** Los demás proyectos se ven en "Otros". */
const MAX_PROJECTS = 5;

/** Proyectos activos del espacio elegido en el selector. */
export function NavProjects({
  projects,
  workspace,
}: {
  projects: ActionResult<ProjectResponse[]> | undefined;
  workspace: ActionResult<Workspace> | undefined;
}) {
  const { isMobile, setOpenMobile } = useSidebar();
  const router = useRouter();
  const [, startTransition] = useTransition();
  const [formOpen, setFormOpen] = useState(false);
  const [editingProject, setEditingProject] = useState<ProjectResponse | null>(null);

  const team = workspace?.ok ? workspace.data.current : null;
  const activeProjects = projects?.ok
    ? projects.data.filter((project) => project.status === ProjectLifecycleStatus.Active)
    : [];

  function openForm(project: ProjectResponse | null) {
    setEditingProject(project);
    setFormOpen(true);
  }

  function handleDeleted(project: ProjectResponse) {
    // `usePathname` no se puede usar aquí: esta barra también se muestra como fallback estático.
    const { pathname } = window.location;
    startTransition(() => {
      if (pathname === `/projects/${project.id}`) router.replace("/projects");
      router.refresh();
    });
  }

  return (
    <SidebarGroup className="group-data-[collapsible=icon]:hidden">
      <SidebarGroupLabel>Proyectos</SidebarGroupLabel>
      <SidebarMenu>
        {projects === undefined ? (
          <ProjectsSkeleton />
        ) : !projects.ok ? (
          <li role="alert" className="px-2 py-1 text-xs text-muted-foreground">
            No se pudieron cargar los proyectos.
          </li>
        ) : activeProjects.length === 0 && team && !canEditTeamContent(team) ? (
          <li className="px-2 py-1 text-xs text-muted-foreground">
            Este equipo no tiene proyectos activos.
          </li>
        ) : activeProjects.length === 0 ? (
          <SidebarMenuItem>
            <SidebarMenuButton onClick={() => openForm(null)}>
              <HugeiconsIcon icon={Add01Icon} strokeWidth={2} />
              <span>
                {projects.data.length > 0
                  ? "Crear proyecto"
                  : team
                    ? "Crear el primer proyecto"
                    : "Crear tu primer proyecto"}
              </span>
            </SidebarMenuButton>
          </SidebarMenuItem>
        ) : (
          activeProjects.slice(0, MAX_PROJECTS).map((project) => (
            <SidebarMenuItem key={project.id}>
              <SidebarMenuButton
                render={<Link href={`/projects/${project.id}?view=kanban`} />}
                onClick={() => setOpenMobile(false)}
              >
                <HugeiconsIcon icon={FolderIcon} strokeWidth={2} color={project.color} />
                <span title={project.name}>{project.name}</span>
              </SidebarMenuButton>
              <ProjectActions
                project={project}
                onEdit={openForm}
                onStatusChanged={() => startTransition(() => router.refresh())}
                onDeleted={() => handleDeleted(project)}
                trigger={<SidebarMenuAction showOnHover className="aria-expanded:bg-muted" />}
                icon={MoreHorizontalCircle01Icon}
                showView
                onView={() => setOpenMobile(false)}
                side={isMobile ? "bottom" : "right"}
                align={isMobile ? "end" : "start"}
              />
            </SidebarMenuItem>
          ))
        )}
        <SidebarMenuItem>
          <SidebarMenuButton
            render={<Link href="/projects" />}
            onClick={() => setOpenMobile(false)}
          >
            <HugeiconsIcon icon={MoreHorizontalCircle01Icon} strokeWidth={2} />
            <span>Otros</span>
          </SidebarMenuButton>
        </SidebarMenuItem>
      </SidebarMenu>
      <ProjectFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        project={editingProject}
        defaultTeam={workspace?.ok ? getNewProjectTeam(workspace.data) : null}
        onSaved={() => startTransition(() => router.refresh())}
      />
    </SidebarGroup>
  );
}

function ProjectsSkeleton() {
  return ["w-3/4", "w-1/2", "w-2/3"].map((width) => (
    <li key={width} className="flex h-8 items-center gap-2 px-2">
      <Skeleton className="size-4" />
      <Skeleton className={`h-4 ${width}`} />
    </li>
  ));
}
