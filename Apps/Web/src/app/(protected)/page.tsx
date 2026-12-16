import Projects from "@/components/main-page/section-projects";
import { Summary } from "@/components/main-page/section-summary";
import Tasks from "@/components/main-page/section-tasks";
import { Separator } from "@/components/ui/separator";
import { TaskCurrentStatus, TaskPriority } from "@/lib/api/tasks";

export default function MainPage() {
  const data = {
    summary: { total: 0, completed: 0, pending: 0 },
    tasks: [
      {
        id: "1",
        title: "Tarea de prueba 1",
        description: null,
        status: TaskCurrentStatus.Todo,
        priority: TaskPriority.Medium,
        dueDate: "2026-12-25T22:56:19.321Z",
        projectId: null,
        projectName: null,
        projectColor: null,
        createdAt: "2026-12-15T22:56:19.321Z",
        updatedAt: "2026-12-15T22:56:19.321Z",
      },
      {
        id: "2",
        title: "Tarea de prueba 2",
        description: null,
        status: TaskCurrentStatus.Done,
        priority: TaskPriority.High,
        dueDate: null,
        projectId: "15",
        projectName: "Proyecto UwU",
        projectColor: "#F54927",
        createdAt: "2026-12-15T22:56:19.321Z",
        updatedAt: "2026-12-15T22:56:19.321Z",
      },
    ],
    projects: [
      {
        id: "15",
        name: "Proyecto UwU",
        description: null,
        color: "#F54927",
        teamId: null,
        teamName: null,
        createdAt: "2026-12-15T22:56:19.321Z",
        updatedAt: "2026-12-15T22:56:19.321Z",
      },
    ],
  };

  return (
    <main className="p-2">
      <Summary counts={data.summary} projectCount={0} />

      <div className="grid gap-4 mt-4 xl:grid-cols-3">
        <Tasks tasks={data.tasks} />
        <Projects projects={data.projects} />
      </div>
    </main>
  );
}
