"use client";

import { useEffect, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, CheckListIcon, KanbanIcon } from "@hugeicons/core-free-icons";
import TasksList from "@/components/my-tasks-page/section-tasks-list";
import TasksKanban from "@/components/my-tasks-page/section-tasks-kanban";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TaskResponse } from "@/lib/api/tasks";
import { cn } from "@/lib/util/utils";

/** Kanban y lista de las tareas del usuario o, si se indica `project`, solo las de ese proyecto. */
export default function ViewTasks({
  project,
  refreshKey = 0,
  onTasksChanged,
}: {
  project?: Pick<ProjectResponse, "id" | "name" | "teamId" | "readOnly">;
  /** Al incrementarse, también se vuelven a pedir las tareas. */
  refreshKey?: number;
  onTasksChanged?: () => void;
}) {
  const searchParams = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const [formOpen, setFormOpen] = useState(false);
  const [editingTask, setEditingTask] = useState<TaskResponse | null>(null);
  // Al incrementarse, la vista activa vuelve a pedir sus tareas.
  const [reloadKey, setReloadKey] = useState(0);

  const view = searchParams.get("view") === "list" ? "list" : "kanban";

  useEffect(() => {
    const params = new URLSearchParams(searchParams.toString());
    const isOnlyView =
      params.size === 0 ||
      (params.size === 1 && (params.get("view") === "list" || params.get("view") === "kanban"));

    if (isOnlyView) return;

    router.replace(`${pathname}?view=${view}`, { scroll: false });
  }, [pathname, router, searchParams, view]);

  function handleViewChange(next: string) {
    const nextView = next === "list" ? "list" : "kanban";
    router.replace(`${pathname}?view=${nextView}`, { scroll: false });
  }

  function openForm(task: TaskResponse | null) {
    setEditingTask(task);
    setFormOpen(true);
  }

  function reload() {
    setReloadKey((current) => current + 1);
    onTasksChanged?.();
  }

  const canCreate = !project?.readOnly;
  const viewProps = {
    canCreate,
    projectId: project?.id,
    reloadKey: reloadKey + refreshKey,
    onCreate: () => openForm(null),
    onEdit: openForm,
    onChanged: reload,
  };

  return (
    <Tabs
      value={view}
      onValueChange={handleViewChange}
      className={cn("flex min-h-0 flex-1 flex-col", project ? undefined : "max-sm:mt-2 sm:-mt-7.5")}
    >
      <div className="ml-auto flex shrink-0 items-center gap-2">
        {canCreate && (
          <Button onClick={() => openForm(null)}>
            <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
            Crear tarea
          </Button>
        )}
        <TabsList>
          <TabsTrigger value="kanban">
            <HugeiconsIcon icon={KanbanIcon} />
            Kanban
          </TabsTrigger>
          <TabsTrigger value="list">
            <HugeiconsIcon icon={CheckListIcon} />
            Lista
          </TabsTrigger>
        </TabsList>
      </div>
      <TabsContent value="kanban" keepMounted className="flex-1 min-h-0 overflow-auto">
        <TasksKanban active={view === "kanban"} onStatusSaved={onTasksChanged} {...viewProps} />
      </TabsContent>
      <TabsContent value="list" keepMounted className="flex-1 min-h-0 overflow-auto">
        <TasksList
          active={view === "list"}
          showAssignee={project?.teamId !== null}
          {...viewProps}
        />
      </TabsContent>
      <TaskFormDrawer
        open={formOpen}
        onOpenChange={setFormOpen}
        task={editingTask}
        defaultProject={project}
        onSaved={reload}
      />
    </Tabs>
  );
}
