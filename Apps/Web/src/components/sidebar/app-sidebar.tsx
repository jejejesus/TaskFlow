"use client";

import * as React from "react";

import { NavMain } from "@/components/sidebar/nav-main";
import { NavProjects } from "@/components/sidebar/nav-projects";
import { NavSecondary } from "@/components/sidebar/nav-secondary";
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
import { HugeiconsIcon } from "@hugeicons/react";
import {
  CheckListIcon,
  Activity01Icon,
  Notification01Icon,
  ChartRingIcon,
  SentIcon,
  CropIcon,
  MapsIcon,
  TaskDaily01Icon,
  DashboardSpeed01Icon,
  KanbanIcon,
} from "@hugeicons/core-free-icons";

const data = {
  user: {
    name: "Jesús Bañuelos",
    email: "jesus.banuelos@gmail.com",
    avatar: "https://api.dicebear.com/11.x/dylan/svg?seed=Jes%C3%BAs",
  },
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
  projects: [
    {
      name: "Design Engineering",
      url: "#",
      icon: CropIcon,
    },
    {
      name: "Sales & Marketing",
      url: "#",
      icon: CropIcon,
    },
    {
      name: "Travel",
      url: "#",
      icon: MapsIcon,
    },
  ],
};
export function AppSidebar({ ...props }: React.ComponentProps<typeof Sidebar>) {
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
      </SidebarHeader>
      <SidebarContent>
        <NavMain items={data.navMain} />
        <NavProjects projects={data.projects} />
        <NavSecondary items={data.navSecondary} className="mt-auto" />
      </SidebarContent>
      <SidebarFooter>
        <NavUser user={data.user} />
      </SidebarFooter>
    </Sidebar>
  );
}
