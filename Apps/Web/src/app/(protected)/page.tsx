import Projects from "@/components/main-page/section-projects";
import { Summary } from "@/components/main-page/section-summary";
import Tasks from "@/components/main-page/section-tasks";
import { QuickCreateDefaults } from "@/components/quick-create/quick-create-provider";
import RefreshOnTaskChanges from "@/components/realtime/refresh-on-task-changes";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { serverProjects, serverTasks } from "@/lib/api/server";
import { ProjectLifecycleStatus } from "@/lib/api/projects";
import {
  ApiError,
  TaskAllowedSortFields,
  TaskCurrentStatus,
  type GetTasksQuery,
  type TaskResponse,
} from "@/lib/api/tasks";
import { getNewProjectTeam } from "@/lib/api/teams";
import { getWorkspace } from "@/lib/api/workspace";
import { Suspense } from "react";

const SHOWN_TASKS = 6;

/** Las tareas asignadas a la persona y sin terminar que vencen antes. */
async function getMyOpenTasks(): Promise<TaskResponse[]> {
  const query: GetTasksQuery = {
    Page: 1,
    PageSize: SHOWN_TASKS,
    AssignedToMe: true,
    IncludeSubtasks: true,
    SortBy: TaskAllowedSortFields.DueDate,
    SortDirection: "asc",
  };
  const pages = await Promise.all([
    serverTasks.list({ ...query, Status: TaskCurrentStatus.InProgress }),
    serverTasks.list({ ...query, Status: TaskCurrentStatus.Todo }),
  ]);
  const dueTime = ({ dueDate }: TaskResponse) => (dueDate ? Date.parse(dueDate) : Infinity);

  // Con la misma fecha van primero las que ya se empezaron.
  return pages
    .flatMap((page) => page.items)
    .sort((a, b) => (dueTime(a) === dueTime(b) ? 0 : dueTime(a) - dueTime(b)))
    .slice(0, SHOWN_TASKS);
}

async function DashboardData() {
  try {
    const [mine, all, completed, pending, projects, workspace] = await Promise.all([
      getMyOpenTasks(),
      serverTasks.list({ Page: 1, PageSize: 1 }),
      serverTasks.list({ Page: 1, PageSize: 1, Status: TaskCurrentStatus.Done }),
      serverTasks.list({ Page: 1, PageSize: 1, Status: TaskCurrentStatus.Todo }),
      serverProjects.list(ProjectLifecycleStatus.Active),
      getWorkspace(),
    ]);
    return (
      <>
        <Summary
          counts={{
            total: all.totalCount,
            completed: completed.totalCount,
            pending: pending.totalCount,
          }}
          projectCount={projects.length}
        />

        <div className="flex-1 gap-4 mt-4 grid xl:grid-cols-3">
          <Tasks tasks={mine} hasOtherTasks={all.totalCount > 0} />
          <Projects
            projects={projects}
            newProjectTeam={workspace.ok ? getNewProjectTeam(workspace.data) : null}
          />
        </div>
      </>
    );
  } catch (error) {
    return (
      <Alert variant="destructive" className="max-w-md" role="alert">
        <AlertTitle>Error al cargar datos</AlertTitle>
        <AlertDescription>
          {error instanceof ApiError ? error.message : "No se pudo conectar con el servidor."}
        </AlertDescription>
      </Alert>
    );
  }
}

export default function MainPage() {
  return (
    <main className="flex flex-1 flex-col p-2 min-h-0">
      <RefreshOnTaskChanges />
      <QuickCreateDefaults assignToMe />
      <Suspense
        fallback={
          <>
            <Summary counts={{ total: 0, completed: 0, pending: 0 }} projectCount={0} loading />

            <div className="flex-1 gap-4 mt-4 grid xl:grid-cols-3">
              <Tasks tasks={[]} loading />
              <Projects projects={[]} loading />
            </div>
          </>
        }
      >
        <DashboardData />
      </Suspense>
    </main>
  );
}
