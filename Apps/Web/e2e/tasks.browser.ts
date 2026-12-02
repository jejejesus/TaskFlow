import { test, expect, type Page } from "@playwright/test";
import { TestServer } from "./server";
import { projects } from "./mock-api";

const server = new TestServer();

test.beforeAll(async () => {
  try {
    await server.start();
  } catch (error) {
    await server.close();
    throw error;
  }
});

test.afterAll(async () => server.close());

test.beforeEach(async ({ context }) => {
  server.api.reset();
  await context.addCookies([{ name: "auth_token", value: "e2e-valid", url: server.baseUrl }]);
});

function column(page: Page, name: string) {
  return page.getByRole("region", { name, exact: true });
}

async function drag(page: Page, title: string, destination: string) {
  const handle = page.getByRole("button", { name: `Arrastrar ${title}` });
  const target = column(page, destination);
  const sourceBox = await handle.boundingBox();
  const targetBox = await target.boundingBox();
  if (!sourceBox || !targetBox) throw new Error("Drag source or destination is not visible");
  await page.mouse.move(sourceBox.x + sourceBox.width / 2, sourceBox.y + sourceBox.height / 2);
  await page.mouse.down();
  await page.mouse.move(
    sourceBox.x + sourceBox.width / 2 + 10,
    sourceBox.y + sourceBox.height / 2,
    { steps: 2 },
  );
  await page.mouse.move(targetBox.x + targetBox.width / 2, targetBox.y + 30, { steps: 12 });
  await page.mouse.up();
}

async function expectPatch(status: number) {
  await expect
    .poll(() =>
      server.api.calls
        .filter((call) => call.method === "PATCH")
        .map((call) => ({ token: call.token, body: call.body })),
    )
    .toEqual([{ token: "e2e-valid", body: { status } }]);
}

test("filters and paginates the list, preserving URL state and restoring it on reload", async ({
  page,
}) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=list`);
  await expect(page.getByText("Informe 01", { exact: true })).toBeVisible();
  await page.getByPlaceholder("Buscar...").fill("Informe");
  await expect.poll(() => new URL(page.url()).searchParams.get("search")).toBe("Informe");
  await page.getByRole("combobox").nth(0).click();
  await page.getByRole("option", { name: "Pendiente" }).click();
  await expect.poll(() => new URL(page.url()).searchParams.get("status")).toBe("1");
  await page.getByRole("combobox").nth(1).click();
  await page.getByRole("option", { name: "Alta" }).click();
  await expect.poll(() => new URL(page.url()).searchParams.get("priority")).toBe("3");
  await expect(page.getByText("Informe 10", { exact: true })).toBeVisible();
  await expect(page.getByText("Informe 11", { exact: true })).not.toBeVisible();
  await page.getByRole("button", { name: "Go to next page" }).click();
  await expect.poll(() => new URL(page.url()).searchParams.get("page")).toBe("2");
  await expect(page.getByText("Informe 11", { exact: true })).toBeVisible();
  const params = new URL(page.url()).searchParams;
  expect(Object.fromEntries(params)).toMatchObject({
    view: "list",
    page: "2",
    search: "Informe",
    status: "1",
    priority: "3",
  });
  await expect
    .poll(() =>
      server.api.calls.some((call) => {
        const url = new URL(call.path, "http://localhost");
        return (
          call.token === "e2e-valid" &&
          url.pathname === "/api/tasks" &&
          url.searchParams.get("Page") === "2" &&
          url.searchParams.get("Search") === "Informe" &&
          url.searchParams.get("Status") === "1" &&
          url.searchParams.get("Priority") === "3"
        );
      }),
    )
    .toBe(true);
  await page.reload();
  await expect(page.getByPlaceholder("Buscar...")).toHaveValue("Informe");
  await expect(page.getByText("Informe 11", { exact: true })).toBeVisible();
  await page.getByRole("tab", { name: "Kanban" }).click();
  await expect.poll(() => new URL(page.url()).search).toBe("?view=kanban");
  await expect(column(page, "Completada").getByRole("heading", { name: "Otra 24" })).toBeVisible();
});

test("creates a task in a selected project and displays it after reload", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  await page.getByRole("button", { name: "Crear tarea", exact: true }).click();
  const dialog = page.getByRole("dialog", { name: "Nueva tarea" });
  await dialog.getByLabel("Título").fill("Preparar lanzamiento");
  await dialog.getByLabel("Descripción").fill("Revisar materiales");
  await dialog.getByLabel("Proyecto").click();
  await page.getByRole("option", { name: projects[0].name }).click();
  await dialog.getByRole("button", { name: "Guardar" }).click();
  await expect(dialog).toBeHidden();
  await expect
    .poll(() =>
      server.api.calls
        .filter((call) => call.method === "POST" && call.path === "/api/tasks")
        .map(({ token, body }) => ({ token, body })),
    )
    .toEqual([
      {
        token: "e2e-valid",
        body: {
          title: "Preparar lanzamiento",
          description: "Revisar materiales",
          priority: 1,
          dueDate: null,
          projectId: projects[0].id,
        },
      },
    ]);
  const card = column(page, "Pendiente")
    .locator("article")
    .filter({ has: page.getByRole("heading", { name: "Preparar lanzamiento" }) });
  await expect(card.getByText(projects[0].name, { exact: true })).toBeVisible();
  await page.reload();
  await expect(card.getByText(projects[0].name, { exact: true })).toBeVisible();
});

test("moves an existing task between projects and then unassigns it", async ({ page }) => {
  const task = server.api.tasks[0];
  Object.assign(task, {
    projectId: projects[0].id,
    projectName: projects[0].name,
    projectColor: projects[0].color,
  });
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  const card = column(page, "Pendiente")
    .locator("article")
    .filter({ has: page.getByRole("heading", { name: task.title }) });
  await expect(card.getByText(projects[0].name, { exact: true })).toBeVisible();
  for (const project of [projects[1], null]) {
    await card.getByRole("button", { name: `Editar ${task.title}` }).click();
    const dialog = page.getByRole("dialog", { name: "Editar tarea" });
    await dialog.getByLabel("Proyecto").click();
    await page.getByRole("option", { name: project?.name ?? "Sin proyecto" }).click();
    await dialog.getByRole("button", { name: "Guardar" }).click();
    await expect(dialog).toBeHidden();
    if (project) await expect(card.getByText(project.name)).toBeVisible();
    else {
      await expect(card.getByText(projects[1].name)).toHaveCount(0);
      await expect(card.getByRole("heading", { name: task.title })).toBeVisible();
    }
  }
  await expect
    .poll(() =>
      server.api.calls
        .filter((call) => call.method === "PUT")
        .map(({ path, token, body }) => ({ path, token, body })),
    )
    .toEqual(
      [projects[1].id, null].map((projectId) => ({
        path: `/api/tasks/${task.id}`,
        token: "e2e-valid",
        body: { title: task.title, description: "", priority: 3, dueDate: null, projectId },
      })),
    );
  await page.reload();
  await expect(card.getByRole("heading", { name: task.title })).toBeVisible();
  await expect(card.getByText(projects[0].name, { exact: true })).toHaveCount(0);
  await expect(card.getByText(projects[1].name)).toHaveCount(0);
});

test("clears filters from the no-results state", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=list&search=NoExiste&status=1&priority=3`);
  await expect(page.getByText("Sin resultados", { exact: true })).toBeVisible();
  await expect(
    page.getByText("No hay tareas que coincidan con los filtros seleccionados."),
  ).toBeVisible();
  await page.getByRole("button", { name: "Limpiar filtros" }).click();
  await expect(page.getByText("Informe 01", { exact: true })).toBeVisible();
  await expect(page.getByPlaceholder("Buscar...")).toHaveValue("");
  const params = new URL(page.url()).searchParams;
  expect(params.get("view")).toBe("list");
  expect(params.get("search")).toBeNull();
  expect(params.get("status")).toBeNull();
  expect(params.get("priority")).toBeNull();
});

test("clears a search entered in the list", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=list`);
  await page.getByPlaceholder("Buscar...").fill("NoExiste");
  await expect(page.getByText("Sin resultados", { exact: true })).toBeVisible();
  await page.getByPlaceholder("Buscar...").fill("Otra búsqueda");
  await page.getByRole("button", { name: "Limpiar filtros" }).click();
  await expect(page.getByText("Informe 01", { exact: true })).toBeVisible();
  await expect(page.getByPlaceholder("Buscar...")).toHaveValue("");
  expect(new URL(page.url()).searchParams.has("search")).toBe(false);
});

test("creates the first task from an empty list", async ({ page }) => {
  server.api.tasks = [];
  await page.goto(`${server.baseUrl}/my-tasks?view=list`);
  await expect(page.getByText("Sin tareas", { exact: true })).toBeVisible();
  await expect(page.getByText("Todavía no tienes tareas.")).toBeVisible();
  await page.getByRole("button", { name: "Crear primera tarea" }).click();
  const dialog = page.getByRole("dialog", { name: "Nueva tarea" });
  await dialog.getByLabel("Título").fill("Primera tarea");
  await dialog.getByRole("button", { name: "Guardar" }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByRole("cell", { name: "Primera tarea", exact: true })).toBeVisible();
  await expect
    .poll(() => server.api.calls.filter((call) => call.method === "POST").map((call) => call.body))
    .toEqual([
      { title: "Primera tarea", description: "", priority: 1, dueDate: null, projectId: null },
    ]);
});

test("retries a transient task load failure without losing list filters or URL", async ({
  page,
}) => {
  server.api.listFailuresRemaining = 1;
  const query = "view=list&page=2&search=Informe&status=1&priority=3";
  await page.goto(`${server.baseUrl}/my-tasks?${query}`);
  await expect(page.getByRole("alert").getByText("Error al cargar tareas")).toBeVisible();
  await page.getByRole("button", { name: "Reintentar" }).click();
  await expect(page.getByText("Informe 11", { exact: true })).toBeVisible();
  expect(new URL(page.url()).search).toBe(`?${query}`);
  await expect(page.getByPlaceholder("Buscar...")).toHaveValue("Informe");
  const calls = server.api.calls.filter(
    (call) => call.method === "GET" && call.path.startsWith("/api/tasks"),
  );
  expect(calls).toHaveLength(2);
  for (const call of calls) {
    expect(call.token).toBe("e2e-valid");
    expect(Object.fromEntries(new URL(call.path, "http://localhost").searchParams)).toMatchObject({
      Page: "2",
      Search: "Informe",
      Status: "1",
      Priority: "3",
    });
  }
});

test("shows the sort direction tooltip and orders titles in both directions", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=list`);
  await page.getByRole("combobox").nth(2).click();
  await page.getByRole("option", { name: "Título" }).click();
  const ascending = page.getByRole("button", { name: "Orden ascendente" });
  await ascending.hover();
  await expect(page.getByText("Menor a mayor", { exact: true })).toBeVisible();
  await expect(page.getByRole("row").nth(1)).toContainText("Informe 01");
  await ascending.click();
  await expect.poll(() => new URL(page.url()).searchParams.get("sortDirection")).toBe("desc");
  await expect(page.getByRole("row").nth(1)).toContainText("Otra 24");
  const descending = page.getByRole("button", { name: "Orden descendente" });
  await page.getByRole("heading", { name: "Mis tareas" }).hover();
  await descending.hover();
  await expect(page.getByText("Mayor a menor", { exact: true })).toBeVisible();
  await descending.click();
  await expect.poll(() => new URL(page.url()).searchParams.get("sortDirection")).toBe("asc");
  await expect(page.getByRole("row").nth(1)).toContainText("Informe 01");
});

test("moves a card by pointer and persists it through the server action", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await drag(page, "Informe 01", "En progreso");
  await expectPatch(2);
  await expect(
    column(page, "En progreso").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await page.reload();
  await expect(
    column(page, "En progreso").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
});

test("moves a card using the keyboard drag sensor", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  const handle = page.getByRole("button", { name: "Arrastrar Informe 01" });
  await handle.focus();
  await page.keyboard.press("Space");
  await expect(handle).toHaveAttribute("aria-pressed", "true");
  for (let step = 0; step < 12; step++) await page.keyboard.press("ArrowRight");
  await page.keyboard.press("Space");
  await expectPatch(2);
  await expect(
    column(page, "En progreso").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await page.reload();
  await expect(
    column(page, "En progreso").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
});

test("supports keyboard status changes", async ({ page }) => {
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  const card = column(page, "Pendiente")
    .locator("article")
    .filter({ has: page.getByRole("heading", { name: "Informe 01" }) });
  const select = card.getByRole("combobox");
  await select.focus();
  await page.keyboard.press("Enter");
  await page.getByRole("option", { name: "Completada" }).waitFor();
  await page.keyboard.press("End");
  await page.keyboard.press("Enter");
  await expectPatch(3);
  await expect(
    column(page, "Completada").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await page.reload();
  await expect(
    column(page, "Completada").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
});

test("keeps the original card when the status update fails", async ({ page }) => {
  server.api.statusFailure = 500;
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await drag(page, "Informe 01", "En progreso");
  await expectPatch(2);
  await expect(
    page.getByRole("region", { name: "Notifications" }).getByText("Error al cambiar el estatus"),
  ).toBeVisible();
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await expect(
    column(page, "En progreso").getByRole("heading", { name: "Informe 01" }),
  ).toHaveCount(0);
  await page.reload();
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
});

test("shows expired-session UI on page load and permits signing in again", async ({
  page,
  context,
}) => {
  await context.addCookies([{ name: "auth_token", value: "expired", url: server.baseUrl }]);
  await page.goto(`${server.baseUrl}/my-tasks?view=list`);
  await expect(page.getByText("Tu sesión ha expirado. Inicia sesión nuevamente.")).toBeVisible();
  expect(
    server.api.calls.some((call) => call.token === "expired" && call.path.startsWith("/api/tasks")),
  ).toBe(true);
  await page.getByRole("button", { name: "Iniciar sesión" }).click();
  await expect(page).toHaveURL(/\/login/);
  expect((await context.cookies()).find((cookie) => cookie.name === "auth_token")).toBeUndefined();
});

test("shows expired-session UI on a failed mutation without moving the card", async ({ page }) => {
  server.api.statusFailure = 401;
  await page.goto(`${server.baseUrl}/my-tasks?view=kanban`);
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
  await drag(page, "Informe 01", "En progreso");
  await expectPatch(2);
  await expect(page.getByText("Tu sesión ha expirado. Inicia sesión nuevamente.")).toBeVisible();
  await expect(
    column(page, "Pendiente").getByRole("heading", { name: "Informe 01" }),
  ).toBeVisible();
});
