"use client";

import { useEffect, useState } from "react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon, CheckListIcon, KanbanIcon } from "@hugeicons/core-free-icons";
import ListFilter from "@/components/my-tasks-page/list-filter";
import TasksList from "@/components/my-tasks-page/section-tasks-list";
import TasksKanban from "@/components/my-tasks-page/section-tasks-kanban";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useProjectLists } from "@/hooks/use-project-lists";
import { useRealtimeReload } from "@/hooks/use-realtime";
import { parseListFilter, WITHOUT_LIST, type ListFilterValue } from "@/lib/api/lists";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TaskResponse } from "@/lib/api/tasks";
import { affectsTasks } from "@/lib/realtime";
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

  useRealtimeReload(
    (event) => affectsTasks(event, project?.id),
    () => setReloadKey((current) => current + 1),
  );

  const view = searchParams.get("view") === "list" ? "list" : "kanban";

  const { lists, error: listsError } = useProjectLists(project?.id, reloadKey + refreshKey);
  const requestedList = project ? parseListFilter(searchParams.get("list")) : undefined;
  // Una lista eliminada, o el filtro de un proyecto que ya no tiene listas, no se aplica.
  const listExists =
    lists === null ||
    (requestedList === WITHOUT_LIST
      ? lists.length > 0
      : lists.some((item) => item.id === requestedList));
  const list = listExists ? requestedList : undefined;

  const currentQuery = searchParams.toString();
  const cleanQuery = buildViewQuery(view, list);

  useEffect(() => {
    if (currentQuery === "" || currentQuery === cleanQuery) return;

    router.replace(`${pathname}?${cleanQuery}`, { scroll: false });
  }, [pathname, router, currentQuery, cleanQuery]);

  function handleViewChange(next: string) {
    const nextView = next === "list" ? "list" : "kanban";
    router.replace(`${pathname}?${buildViewQuery(nextView, list)}`, { scroll: false });
  }

  function handleListChange(next: ListFilterValue) {
    router.replace(`${pathname}?${buildViewQuery(view, next)}`, { scroll: false });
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
    list,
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
      <div className="flex shrink-0 flex-wrap items-center justify-end gap-2">
        {lists !== null && lists.length > 0 && (
          <div className="w-full min-w-0 sm:mr-auto sm:w-auto">
            <ListFilter lists={lists} value={list} onValueChange={handleListChange} />
          </div>
        )}
        {listsError && (
          <p role="alert" className="mr-auto text-sm text-destructive">
            No se pudieron cargar las listas. {listsError}
          </p>
        )}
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
        defaultListId={list === WITHOUT_LIST ? undefined : list}
        onSaved={reload}
      />
    </Tabs>
  );
}

/** La vista y la lista se guardan en la dirección para poder recargar o compartir la página. */
function buildViewQuery(view: "list" | "kanban", list: ListFilterValue) {
  return new URLSearchParams(list ? { view, list } : { view }).toString();
}
