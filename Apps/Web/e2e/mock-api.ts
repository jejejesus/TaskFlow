import { createServer, type Server } from "node:http";

export type Task = {
  id: string;
  title: string;
  description: string | null;
  status: number;
  priority: number;
  dueDate: string | null;
  projectId: string | null;
  projectName: string | null;
  projectColor: string | null;
  createdAt: string;
  updatedAt: string;
};

type Call = { method: string; path: string; token: string; body?: unknown };
type TaskInput = Pick<Task, "title" | "description" | "priority" | "dueDate" | "projectId">;

export const projects = [
  {
    id: "a711199a-567b-4567-9abc-000000000001",
    name: "Lanzamiento",
    description: "Preparar el lanzamiento",
    color: "#6366f1",
    createdAt: "2026-01-01T00:00:00Z",
    updatedAt: "2026-01-01T00:00:00Z",
  },
  {
    id: "a711199a-567b-4567-9abc-000000000002",
    name: "Operaciones",
    description: "Trabajo de operaciones",
    color: "#10b981",
    createdAt: "2026-01-02T00:00:00Z",
    updatedAt: "2026-01-02T00:00:00Z",
  },
];

export class MockApi {
  readonly calls: Call[] = [];
  tasks: Task[] = [];
  statusFailure = 0;
  listFailuresRemaining = 0;
  private nextId = 25;
  private server?: Server;

  reset() {
    this.calls.length = 0;
    this.statusFailure = 0;
    this.listFailuresRemaining = 0;
    this.nextId = 25;
    this.tasks = Array.from({ length: 24 }, (_, index) => ({
      id: `f711199a-567b-4567-9abc-${String(index + 1).padStart(12, "0")}`,
      title:
        index < 12
          ? `Informe ${String(index + 1).padStart(2, "0")}`
          : `Otra ${String(index + 1).padStart(2, "0")}`,
      description: null,
      status: index < 12 ? 1 : index < 18 ? 2 : 3,
      priority: index < 12 ? 3 : 1,
      dueDate: null,
      projectId: null,
      projectName: null,
      projectColor: null,
      createdAt: "2026-01-01T00:00:00Z",
      updatedAt: "2026-01-01T00:00:00Z",
    }));
  }

  async start(): Promise<number> {
    this.reset();
    this.server = createServer(async (req, res) => {
      const url = new URL(req.url ?? "/", "http://127.0.0.1");
      const token = req.headers.authorization?.replace(/^Bearer /, "") ?? "";
      const chunks: Buffer[] = [];
      for await (const chunk of req) chunks.push(Buffer.from(chunk));
      const text = Buffer.concat(chunks).toString();
      const body: unknown = text ? JSON.parse(text) : undefined;
      this.calls.push({
        method: req.method ?? "GET",
        path: url.pathname + url.search,
        token,
        body,
      });
      res.setHeader("content-type", "application/json");
      const send = (status: number, data: unknown) => {
        res.writeHead(status).end(JSON.stringify(data));
      };
      if (token !== "e2e-valid") return send(401, { error: "Sesión expirada" });
      if (req.method === "GET" && url.pathname === "/api/projects") return send(200, projects);
      if (req.method === "GET" && url.pathname === "/api/tasks") {
        if (this.listFailuresRemaining > 0) {
          this.listFailuresRemaining--;
          return send(503, { error: "Error temporal al cargar tareas" });
        }
        const p = url.searchParams;
        let items = this.tasks.filter(
          (task) =>
            (!p.has("Status") || task.status === Number(p.get("Status"))) &&
            (!p.has("Priority") || task.priority === Number(p.get("Priority"))) &&
            (!p.has("Search") || task.title.toLowerCase().includes(p.get("Search")!.toLowerCase())),
        );
        if (p.get("SortBy") === "title")
          items = [...items].sort((a, b) => a.title.localeCompare(b.title));
        if (p.get("SortDirection") === "desc") items = [...items].reverse();
        const page = Number(p.get("Page") ?? 1);
        const pageSize = Number(p.get("PageSize") ?? 10);
        return send(200, {
          items: items.slice((page - 1) * pageSize, page * pageSize),
          page,
          pageSize,
          totalCount: items.length,
          totalPages: Math.ceil(items.length / pageSize),
        });
      }
      const taskMatch = url.pathname.match(/^\/api\/tasks\/([^/]+)$/);
      if (req.method === "GET" && taskMatch) {
        const task = this.tasks.find((item) => item.id === taskMatch[1]);
        return task ? send(200, task) : send(404, { error: "No encontrado" });
      }
      if (
        (req.method === "POST" && url.pathname === "/api/tasks") ||
        (req.method === "PUT" && taskMatch)
      ) {
        const input = body as TaskInput;
        const project = projects.find((item) => item.id === input.projectId);
        if (input.projectId && !project) return send(400, { error: "Proyecto no encontrado" });
        const task = taskMatch ? this.tasks.find((item) => item.id === taskMatch[1]) : undefined;
        if (taskMatch && !task) return send(404, { error: "No encontrado" });
        const now = new Date().toISOString();
        const result: Task = {
          id: task?.id ?? `f711199a-567b-4567-9abc-${String(this.nextId++).padStart(12, "0")}`,
          title: input.title,
          description: input.description,
          status: task?.status ?? 1,
          priority: input.priority,
          dueDate: input.dueDate,
          projectId: project?.id ?? null,
          projectName: project?.name ?? null,
          projectColor: project?.color ?? null,
          createdAt: task?.createdAt ?? now,
          updatedAt: now,
        };
        if (task) Object.assign(task, result);
        else this.tasks.push(result);
        return send(task ? 200 : 201, result);
      }
      const match = url.pathname.match(/^\/api\/tasks\/([^/]+)\/status$/);
      if (req.method === "PATCH" && match) {
        if (this.statusFailure)
          return send(this.statusFailure, { error: "Actualización rechazada" });
        const task = this.tasks.find((item) => item.id === match[1]);
        if (!task) return send(404, { error: "No encontrado" });
        task.status = (body as { status: number }).status;
        return send(200, task);
      }
      return send(404, { error: "No encontrado" });
    });
    return new Promise((resolve, reject) => {
      this.server!.once("error", reject);
      this.server!.listen(0, "127.0.0.1", () =>
        resolve((this.server!.address() as { port: number }).port),
      );
    });
  }

  async close() {
    if (this.server)
      await new Promise<void>((resolve, reject) =>
        this.server!.close((error) => (error ? reject(error) : resolve())),
      );
  }
}
