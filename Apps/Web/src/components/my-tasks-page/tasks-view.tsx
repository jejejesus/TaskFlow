"use client";

import { useEffect } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { CheckListIcon, KanbanIcon } from "@hugeicons/core-free-icons";
import TasksList from "@/components/my-tasks-page/section-tasks-list";
import TasksKanban from "@/components/my-tasks-page/section-tasks-kanban";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";

export default function ViewTasks() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const view = searchParams.get("view") === "list" ? "list" : "kanban";

  useEffect(() => {
    const params = new URLSearchParams(searchParams.toString());
    const isOnlyView =
      params.size === 0 ||
      (params.size === 1 &&
        (params.get("view") === "list" || params.get("view") === "kanban"));

    if (isOnlyView) return;

    router.replace(`${pathname}?view=${view}`, { scroll: false });
  }, [pathname, router, searchParams, view]);

  function handleViewChange(next: string) {
    const nextView = next === "list" ? "list" : "kanban";
    router.replace(`${pathname}?view=${nextView}`, { scroll: false });
  }

  return (
    <Tabs
      value={view}
      onValueChange={handleViewChange}
      className="flex flex-1 flex-col min-h-0  -mt-7.5"
    >
      <TabsList className="ml-auto shrink-0">
        <TabsTrigger value="kanban">
          <HugeiconsIcon icon={KanbanIcon} />
          Kanban
        </TabsTrigger>
        <TabsTrigger value="list">
          <HugeiconsIcon icon={CheckListIcon} />
          Lista
        </TabsTrigger>
      </TabsList>
      <TabsContent value="kanban" className="flex-1 min-h-0 overflow-auto">
        <TasksKanban />
      </TabsContent>
      <TabsContent value="list" keepMounted className="flex-1 min-h-0 overflow-auto">
        <TasksList />
      </TabsContent>
    </Tabs>
  );
}
