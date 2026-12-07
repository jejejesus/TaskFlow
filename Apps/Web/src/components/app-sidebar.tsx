"use client";

import * as React from "react";

import { NavMain } from "@/components/nav-main";
import { NavUser } from "@/components/nav-user";
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarHeader,
  SidebarMenuButton,
  SidebarRail,
} from "@/components/ui/sidebar";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  Activity01Icon,
  DashboardSpeed01Icon,
  CheckListIcon,
  ChartGanttIcon,
  Notification01Icon,
  TaskDaily01Icon,
  KanbanIcon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";

const data = {
  navMain: [
    {
      title: "Inicio",
      url: "/",
      icon: DashboardSpeed01Icon,
      isActive: true,
      items: [],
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
      title: "Proyectos",
      url: "/projects",
      icon: ChartGanttIcon,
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
};

export function AppSidebar({
  user,
  ...props
}: React.ComponentProps<typeof Sidebar> & {
  user: { name: string; email: string; profilePhotoUrl?: string | null };
}) {
  return (
    <Sidebar collapsible="icon" {...props}>
      <SidebarHeader>
        <SidebarMenuButton
          size="lg"
          className="data-open:bg-sidebar-accent data-open:text-sidebar-accent-foreground"
        >
          <div className="flex aspect-square size-8 items-center justify-center rounded-lg bg-sidebar-primary text-sidebar-primary-foreground">
            <HugeiconsIcon icon={TaskDaily01Icon} strokeWidth={2} className="size-4" />
          </div>
          <div className="grid flex-1 text-left text-sm leading-tight">
            <span className="truncate font-medium">TaskFlow</span>
          </div>
        </SidebarMenuButton>
      </SidebarHeader>
      <SidebarContent>
        <NavMain items={data.navMain} />
      </SidebarContent>
      <SidebarFooter>
        <NavUser user={user} />
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  );
}
