import Projects from "@/components/main-page/section-projects";
import { Summary } from "@/components/main-page/section-summary";
import Tasks from "@/components/main-page/section-tasks";
import RefreshOnTaskChanges from "@/components/realtime/refresh-on-task-changes";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { serverProjects, serverTasks } from "@/lib/api/server";
import { ApiError, TaskCurrentStatus } from "@/lib/api/tasks";
import { getNewProjectTeam } from "@/lib/api/teams";
import { getWorkspace } from "@/lib/api/workspace";
import { Suspense } from "react";

async function DashboardData() {
  try {
    const [recent, completed, pending, projects, workspace] = await Promise.all([
      serverTasks.list({ Page: 1, PageSize: 6 }),
      serverTasks.list({ Page: 1, PageSize: 1, Status: TaskCurrentStatus.Done }),
      serverTasks.list({ Page: 1, PageSize: 1, Status: TaskCurrentStatus.Todo }),
      serverProjects.list(),
      getWorkspace(),
    ]);
    return (
      <>
        <Summary
          counts={{
            total: recent.totalCount,
            completed: completed.totalCount,
            pending: pending.totalCount,
          }}
          projectCount={projects.length}
        />

        <div className="flex-1 gap-4 mt-4 grid xl:grid-cols-3">
          <Tasks tasks={recent.items} />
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
