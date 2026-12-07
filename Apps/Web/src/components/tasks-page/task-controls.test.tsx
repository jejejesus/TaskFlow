// @vitest-environment jsdom
import "@testing-library/jest-dom/vitest";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { TaskCurrentStatus, TaskPriority } from "@/lib/api/tasks";

const actions = vi.hoisted(() => ({ save: vi.fn(), remove: vi.fn(), projects: vi.fn() }));
vi.mock("@/actions/data-actions", () => ({
  listProjectsAction: actions.projects,
  saveTaskAction: actions.save,
  deleteTaskAction: actions.remove,
}));
vi.mock("@/actions/auth-actions", () => ({ logoutAction: vi.fn() }));
vi.mock("@/actions/mention-actions", () => ({ searchMentionsAction: vi.fn() }));
vi.mock("@/components/ui/toast", () => ({ toast: { add: vi.fn() } }));
import TaskFormDialog from "./task-form";
import TasksList, { TaskQuery } from "./list-section";

const task = {
  id: "f711199a-567b-4567-9abc-0123456789ab",
  title: "Informe",
  description: null,
  status: TaskCurrentStatus.Todo,
  priority: TaskPriority.Low,
  dueDate: "2026-05-01T12:00:00.000Z",
  projectId: "f711199a-567b-4567-9abc-0123456789ab",
  projectName: "Trabajo",
  projectColor: "#123456",
  createdAt: "2026-01-01T00:00:00Z",
  updatedAt: "2026-01-01T00:00:00Z",
};

beforeEach(() => {
  actions.projects.mockReset();
  actions.projects.mockResolvedValue({
    success: true,
    data: [
      { id: task.projectId, name: "Trabajo", color: "#123456" },
      { id: "f711199a-567b-4567-9abc-0123456789ac", name: "Personal", color: "#654321" },
    ],
  });
});

afterEach(() => {
  cleanup();
  vi.useRealTimers();
  vi.clearAllMocks();
});

describe("shared task controls", () => {
  it("preserves an existing assignment and ISO date when editing", async () => {
    actions.save.mockResolvedValueOnce({ success: true, data: task });
    const onOpenChange = vi.fn();
    render(<TaskFormDialog open onOpenChange={onOpenChange} task={task} />);
    await waitFor(() => expect(screen.getByRole("button", { name: "Guardar" })).not.toBeDisabled());
    fireEvent.click(screen.getByRole("button", { name: "Guardar" }));
    await waitFor(() => expect(onOpenChange).toHaveBeenCalledWith(false));
    expect(actions.save).toHaveBeenCalledWith(
      task.id,
      expect.objectContaining({ projectId: task.projectId, dueDate: task.dueDate }),
    );
  });

  it.each([
    { task: null, defaultProjectId: undefined, selection: "Trabajo", expected: task.projectId },
    {
      task,
      defaultProjectId: undefined,
      selection: "Personal",
      expected: "f711199a-567b-4567-9abc-0123456789ac",
    },
    { task, defaultProjectId: undefined, selection: "Sin proyecto", expected: null },
  ])(
    "saves the selected project: $selection",
    async ({ task: edited, defaultProjectId, selection, expected }) => {
      actions.save.mockResolvedValueOnce({ success: true, data: task });
      render(
        <TaskFormDialog
          open
          onOpenChange={vi.fn()}
          task={edited}
          defaultProjectId={defaultProjectId}
        />,
      );
      if (!edited)
        fireEvent.change(screen.getByLabelText(/Título/), { target: { value: "Nueva" } });
      await waitFor(() => expect(screen.getByRole("combobox", { name: "Proyecto" })).toBeEnabled());
      fireEvent.click(screen.getByRole("combobox", { name: "Proyecto" }));
      const option = await screen.findByRole("option", { name: selection });
      fireEvent.pointerDown(option, { pointerType: "mouse" });
      fireEvent.click(option, { detail: 1 });
      fireEvent.click(screen.getByRole("button", { name: "Guardar" }));
      await waitFor(() =>
        expect(actions.save).toHaveBeenCalledWith(
          edited?.id ?? null,
          expect.objectContaining({ projectId: expected }),
        ),
      );
    },
  );

  it("allows retrying a project loading failure without submitting the form", async () => {
    actions.projects.mockResolvedValueOnce({ success: false, error: "Proyectos no disponibles" });
    render(<TaskFormDialog open onOpenChange={vi.fn()} task={task} />);
    expect(await screen.findByText("Proyectos no disponibles")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Guardar" })).toBeDisabled();
    fireEvent.click(screen.getByRole("button", { name: "Reintentar proyectos" }));
    await waitFor(() => expect(screen.getByRole("button", { name: "Guardar" })).toBeEnabled());
    expect(screen.getByRole("combobox", { name: "Proyecto" })).toHaveTextContent("Trabajo");
  });

  it("duplicates the task with its project and date", async () => {
    actions.save.mockResolvedValueOnce({ success: true, data: task });
    const onSaved = vi.fn();
    render(
      <TasksList
        tasks={{ items: [task], page: 1, pageSize: 10, totalCount: 1, totalPages: 1 }}
        queryParams={{}}
        onEdit={vi.fn()}
        onDelete={vi.fn()}
        onSaved={onSaved}
        onQueryChange={vi.fn()}
        onPageChange={vi.fn()}
      />,
    );
    fireEvent.click(screen.getByRole("button", { name: "Acciones de Informe" }));
    fireEvent.click(await screen.findByText("Duplicar"));
    await waitFor(() => expect(onSaved).toHaveBeenCalled());
    expect(actions.save).toHaveBeenCalledWith(
      null,
      expect.objectContaining({
        title: "Informe - Copia",
        projectId: task.projectId,
        dueDate: task.dueDate,
      }),
    );
  });

  it("debounces search and resets pagination", () => {
    vi.useFakeTimers();
    const change = vi.fn();
    render(<TaskQuery queryParams={{ Page: 3 }} onQueryChange={change} />);
    fireEvent.change(screen.getByPlaceholderText("Buscar..."), { target: { value: "informe" } });
    act(() => {
      vi.advanceTimersByTime(299);
    });
    expect(change).not.toHaveBeenCalled();
    act(() => {
      vi.advanceTimersByTime(1);
    });
    expect(change).toHaveBeenCalledWith({ Search: "informe", Page: 1 });
  });

  it("cancels a pending search when clearing filters", () => {
    vi.useFakeTimers();
    const change = vi.fn();
    render(
      <TasksList
        tasks={{ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 }}
        queryParams={{ Search: "missing" }}
        onEdit={vi.fn()}
        onDelete={vi.fn()}
        onQueryChange={change}
        onPageChange={vi.fn()}
      />,
    );

    fireEvent.change(screen.getByPlaceholderText("Buscar..."), { target: { value: "new search" } });
    fireEvent.click(screen.getByRole("button", { name: "Limpiar filtros" }));
    act(() => vi.advanceTimersByTime(300));
    expect(change).toHaveBeenCalledOnce();
    expect(change).toHaveBeenCalledWith({
      Search: undefined,
      Status: undefined,
      Priority: undefined,
      Page: 1,
    });
  });

  it("keeps the task dialog open on failure and preserves the default project", async () => {
    actions.save.mockResolvedValueOnce({ success: false, error: "No autorizado", status: 401 });
    const onOpenChange = vi.fn();
    render(
      <TaskFormDialog
        open
        onOpenChange={onOpenChange}
        defaultProjectId="f711199a-567b-4567-9abc-0123456789ab"
      />,
    );
    fireEvent.change(screen.getByLabelText(/Título/), { target: { value: "Informe" } });
    await waitFor(() => expect(screen.getByRole("button", { name: "Guardar" })).not.toBeDisabled());
    fireEvent.click(screen.getByRole("button", { name: "Guardar" }));
    await waitFor(() => expect(screen.getByRole("alert").textContent).toBe("No autorizado"));
    expect(screen.getByText(/sesión ha expirado/i)).toBeTruthy();
    expect(onOpenChange).not.toHaveBeenCalledWith(false);
    expect(actions.save).toHaveBeenCalledWith(
      null,
      expect.objectContaining({
        title: "Informe",
        projectId: "f711199a-567b-4567-9abc-0123456789ab",
        priority: TaskPriority.Low,
      }),
    );
  });
});
