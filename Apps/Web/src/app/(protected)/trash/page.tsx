import { Suspense } from "react";
import { redirect } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Delete02Icon } from "@hugeicons/core-free-icons";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import TrashView from "@/components/trash-page/trash-view";
import { toResult } from "@/lib/api/action-result";
import { serverTrash } from "@/lib/api/server";
import { TRASH_RETENTION_DAYS, TRASH_SEARCH_MAX_LENGTH } from "@/lib/api/trash";
import { getTrashPath } from "@/lib/util/trash-path";

type SearchParams = PageProps<"/trash">["searchParams"];

/** Ignora los valores no válidos de la URL. */
function parseQuery({ search, page }: Awaited<SearchParams>) {
  const Page = Number(page);
  return {
    search: typeof search === "string" ? search.trim().slice(0, TRASH_SEARCH_MAX_LENGTH) : "",
    page: Number.isInteger(Page) && Page > 0 && Page <= 100_000 ? Page : 1,
  };
}

async function TrashData({ searchParams }: { searchParams: SearchParams }) {
  const { search, page } = parseQuery(await searchParams);
  const result = await toResult(() =>
    serverTrash.list({ Search: search || undefined, Page: page, PageSize: 20 }),
  );
  if (!result.ok) return <ProjectsError message={result.error} />;

  // La página pudo quedar vacía, por ejemplo al restaurar su última tarea.
  const lastPage = Math.max(1, result.data.totalPages);
  if (page > lastPage) redirect(getTrashPath(search, lastPage));

  return <TrashView search={search} result={result.data} />;
}

export default function TrashPage({ searchParams }: PageProps<"/trash">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header className="flex flex-col gap-1">
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Delete02Icon} size={30} />
          Papelera
        </h1>
        <p className="text-sm text-muted-foreground">
          Las tareas eliminadas se pueden restaurar durante {TRASH_RETENTION_DAYS} días. Después se
          borran solas.
        </p>
      </header>
      <Suspense fallback={<ProjectsLoading label="Cargando papelera..." />}>
        <TrashData searchParams={searchParams} />
      </Suspense>
    </main>
  );
}
