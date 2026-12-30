"use client";

import { useTransition } from "react";
import { useRouter } from "next/navigation";
import PageNavigation from "@/components/page-navigation";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import type { PagedResponse } from "@/lib/api/helper";
import type { TrashedTaskResponse } from "@/lib/api/trash";
import { affectsTasks } from "@/lib/realtime";
import { getTrashPath } from "@/lib/util/trash-path";
import TrashEmpty from "./trash-empty";
import TrashSearch from "./trash-search";
import TrashTable from "./trash-table";

/** La búsqueda y la página viven en la URL; el servidor vuelve a pedir la lista al cambiarlas. */
export default function TrashView({
  search,
  result,
}: {
  search: string;
  result: PagedResponse<TrashedTaskResponse>;
}) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();
  useRealtimeRefresh((event) => affectsTasks(event));

  function navigate(nextSearch: string, page = 1) {
    startTransition(() => router.replace(getTrashPath(nextSearch, page)));
  }

  function refresh() {
    startTransition(() => router.refresh());
  }

  return (
    <div aria-busy={isPending} className="flex flex-1 flex-col gap-4 pt-3">
      {(search || result.totalCount > 0) && (
        <TrashSearch key={search} search={search} onSearch={navigate} />
      )}

      {result.items.length === 0 ? (
        <TrashEmpty onClear={search ? () => navigate("") : undefined} />
      ) : (
        <>
          <TrashTable tasks={result.items} onChanged={refresh} />
          <PageNavigation
            result={result}
            singular="tarea eliminada"
            plural="tareas eliminadas"
            disabled={isPending}
            onPageChange={(page) => navigate(search, page)}
          />
        </>
      )}
    </div>
  );
}
