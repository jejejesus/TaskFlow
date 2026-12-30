"use client";

import {
  createContext,
  use,
  useEffect,
  useEffectEvent,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from "react";
import TaskFormDrawer from "@/components/my-tasks-page/task-form-drawer";
import type { ProjectResponse } from "@/lib/api/projects";
import type { TaskResponse } from "@/lib/api/tasks";
import { publishRealtimeEvent } from "@/lib/realtime";
import { isPlainShortcut } from "@/lib/util/shortcuts";

export const QUICK_CREATE_KEY = "c";

/** Con qué empieza una tarea nueva según la página abierta. */
type Defaults = {
  project?: Pick<ProjectResponse, "id" | "name">;
  /** Lista de `project`. */
  listId?: string;
  assignToMe?: boolean;
};

const NO_DEFAULTS: Defaults = {};

const QuickCreateContext = createContext<{
  openForm: () => void;
  setDefaults: (defaults: Defaults) => void;
} | null>(null);

function useQuickCreateContext() {
  const context = use(QuickCreateContext);
  if (!context) throw new Error("Falta QuickCreateProvider.");
  return context;
}

/** Abre el formulario para crear una tarea sobre la página actual. */
export function useQuickCreate() {
  return useQuickCreateContext().openForm;
}

/** Lo incluye cada página donde una tarea nueva no empieza vacía. */
export function QuickCreateDefaults({
  projectId,
  projectName,
  listId,
  assignToMe = false,
}: {
  projectId?: string;
  projectName?: string;
  listId?: string;
  assignToMe?: boolean;
}) {
  const { setDefaults } = useQuickCreateContext();

  // Next.js conserva oculta la página anterior al navegar, pero limpia sus efectos.
  useEffect(() => {
    setDefaults({
      project: projectId ? { id: projectId, name: projectName ?? "Proyecto actual" } : undefined,
      listId,
      assignToMe,
    });
    return () => setDefaults(NO_DEFAULTS);
  }, [setDefaults, projectId, projectName, listId, assignToMe]);

  return null;
}

/** Permite crear tareas desde cualquier página, con `useQuickCreate` o la tecla `C`. */
export function QuickCreateProvider({ children }: { children: ReactNode }) {
  const pageDefaults = useRef(NO_DEFAULTS);
  const [open, setOpen] = useState(false);
  // Los de la página donde se abrió, aunque después se navegue a otra.
  const [defaults, setDefaults] = useState(NO_DEFAULTS);

  const context = useMemo(
    () => ({
      openForm() {
        setDefaults(pageDefaults.current);
        setOpen(true);
      },
      setDefaults(next: Defaults) {
        pageDefaults.current = next;
      },
    }),
    [],
  );

  // Si se deja oprimida, la tecla se repite y se escribiría en el título.
  const held = useRef(false);
  const handleKeyDown = useEffectEvent((event: KeyboardEvent) => {
    if (event.repeat) {
      if (held.current) event.preventDefault();
      return;
    }
    held.current = isPlainShortcut(event, QUICK_CREATE_KEY);
    if (!held.current) return;

    event.preventDefault();
    context.openForm();
  });

  useEffect(() => {
    const listener = (event: KeyboardEvent) => handleKeyDown(event);
    document.addEventListener("keydown", listener);
    return () => document.removeEventListener("keydown", listener);
  }, []);

  // El formulario no sabe qué muestra la página, así que le avisa como si fuera un cambio de otros.
  function handleSaved(task: TaskResponse) {
    publishRealtimeEvent({
      type: "task",
      taskId: task.id,
      parentTaskId: task.parentTaskId,
      projectId: task.projectId,
    });
  }

  return (
    <QuickCreateContext value={context}>
      {children}
      <TaskFormDrawer
        open={open}
        onOpenChange={setOpen}
        task={null}
        defaultProject={defaults.project}
        defaultListId={defaults.listId}
        assignToMe={defaults.assignToMe}
        onSaved={handleSaved}
      />
    </QuickCreateContext>
  );
}
