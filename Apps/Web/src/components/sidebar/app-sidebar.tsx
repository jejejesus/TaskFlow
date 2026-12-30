"use client";

import { NavMain } from "@/components/sidebar/nav-main";
import { NavProjects } from "@/components/sidebar/nav-projects";
import { WorkspaceSwitcher } from "@/components/sidebar/workspace-switcher";
import { NavUser } from "@/components/sidebar/nav-user";
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
} from "@/components/ui/sidebar";
import type { ActionResult } from "@/lib/api/action-result";
import type { ProjectResponse } from "@/lib/api/projects";
import type { Workspace } from "@/lib/api/teams";
import {
  CheckListIcon,
  Delete02Icon,
  Activity01Icon,
  Notification01Icon,
  DashboardSpeed01Icon,
  KanbanIcon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { ComponentProps } from "react";
import Image from "next/image";
import icono from "@/../public/icono.svg";
import nombre from "@/../public/nombre-claro.svg";

const data = {
  navMain: [
    {
      title: "Inicio",
      url: "/",
      icon: DashboardSpeed01Icon,
    },

    {
      title: "Kanban",
      url: "/my-tasks?view=kanban",
      icon: KanbanIcon,
    },
    {
      title: "Mis tareas",
      url: "/my-tasks?view=list",
      icon: CheckListIcon,
    },
    {
      title: "Equipos",
      url: "/teams",
      icon: UserGroupIcon,
    },
    {
      title: "Actividad",
      url: "/activity",
      icon: Activity01Icon,
    },
    {
      title: "Notificaciones",
      url: "/notifications",
      icon: Notification01Icon,
    },
    {
      title: "Papelera",
      url: "/trash",
      icon: Delete02Icon,
    },
  ],
};
export function AppSidebar({
  user,
  projects,
  workspace,
  ...props
}: ComponentProps<typeof Sidebar> & {
  user: { name: string; email: string; profilePhotoUrl?: string | null } | undefined;
  /** `undefined` mientras se cargan. */
  projects: ActionResult<ProjectResponse[]> | undefined;
  /** `undefined` mientras se carga. */
  workspace: ActionResult<Workspace> | undefined;
}) {
  return (
    <Sidebar collapsible="icon" {...props}>
      <SidebarHeader>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton size="lg" render={<a href="/" />}>
              <Image src={icono} alt="TaskFlow" width="32" />
              <div className="grid flex-1 leading-tight">
                <Image src={nombre} alt="TaskFlow" width="110" />
              </div>
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
        <WorkspaceSwitcher workspace={workspace} />
      </SidebarHeader>
      <SidebarContent>
        <NavMain items={data.navMain} />
        <NavProjects projects={projects} workspace={workspace} />
      </SidebarContent>
      <SidebarFooter>
        <NavUser user={user} />
      </SidebarFooter>
    </Sidebar>
  );
}
