"use client";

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

  function handleViewChange(next: string) {
    const params = new URLSearchParams(searchParams.toString());
    params.set("view", next);
    router.replace(`${pathname}?${params.toString()}`, { scroll: false });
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
      <TabsContent value="list" className="flex-1 min-h-0 overflow-auto">
        <TasksList />
      </TabsContent>
    </Tabs>
  );
}
