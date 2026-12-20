"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { buildTaskQuery, parseTaskQuery, type GetTasksQuery } from "@/lib/api/tasks";
import { QueryTasks } from "./tasks-query";

export default function TasksFilters() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const pathname = usePathname();

  const queryParams = parseTaskQuery(Object.fromEntries(searchParams));

  function updateQuery(updates: Partial<GetTasksQuery>) {
    const params = new URLSearchParams(buildTaskQuery({ ...queryParams, ...updates }));
    const view = searchParams.get("view");
    if (view) params.set("view", view);
    router.replace(`${pathname}?${params.toString()}`, { scroll: false });
  }

  return <QueryTasks queryParams={queryParams} onQueryChange={updateQuery} />;
}
