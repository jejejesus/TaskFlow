"use client";

import * as React from "react";

import { NavMain } from "@/components/sidebar/nav-main";
import { NavProjects } from "@/components/sidebar/nav-projects";
import { NavSecondary } from "@/components/sidebar/nav-secondary";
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
import { HugeiconsIcon } from "@hugeicons/react";
import {
  CheckListIcon,
  Activity01Icon,
  Notification01Icon,
  ChartRingIcon,
  SentIcon,
  TaskDaily01Icon,
  DashboardSpeed01Icon,
  KanbanIcon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { ComponentProps } from "react";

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
  ],
  navSecondary: [
    {
      title: "Soporte",
      url: "#",
      icon: ChartRingIcon,
    },
    {
      title: "Feedback",
      url: "#",
      icon: SentIcon,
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
    <Sidebar variant="inset" collapsible="icon" {...props}>
      <SidebarHeader>
        <SidebarMenu>
          <SidebarMenuItem>
            <SidebarMenuButton size="lg" render={<a href="#" />}>
              <div className="flex aspect-square size-8 items-center justify-center rounded-lg bg-sidebar-primary text-sidebar-primary-foreground">
                <HugeiconsIcon icon={TaskDaily01Icon} strokeWidth={2} className="size-4" />
              </div>
              <div className="grid flex-1 text-left text-sm leading-tight">
                <span className="truncate font-medium">TaskFlow</span>
              </div>
            </SidebarMenuButton>
          </SidebarMenuItem>
        </SidebarMenu>
        <WorkspaceSwitcher workspace={workspace} />
      </SidebarHeader>
      <SidebarContent>
        <NavMain items={data.navMain} />
        <NavProjects projects={projects} workspace={workspace} />
        <NavSecondary items={data.navSecondary} className="mt-auto" />
      </SidebarContent>
      <SidebarFooter>
        <NavUser user={user} />
      </SidebarFooter>
    </Sidebar>
  );
}
