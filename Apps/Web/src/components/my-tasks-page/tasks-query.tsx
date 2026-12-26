import { useEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { ButtonGroup } from "@/components/ui/button-group";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip";
import { Field, FieldLabel } from "@/components/ui/field";
import { HugeiconsIcon } from "@hugeicons/react";
import { Search01Icon, Sorting01Icon, Sorting02Icon } from "@hugeicons/core-free-icons";
import { statusLabels, priorityLabels, taskSortFieldLabels } from "@/lib/util/constants";
import { taskBoardStatuses, TaskAllowedSortFields, type TaskListQuery } from "@/lib/api/tasks";
import ProjectFilter from "./project-filter";

export function QueryTasks({
  queryParams,
  showProjectFilter,
  onQueryChange,
}: {
  queryParams: TaskListQuery;
  showProjectFilter: boolean;
  onQueryChange: (updates: Partial<TaskListQuery>) => void;
}) {
  const [searchInput, setSearchInput] = useState(queryParams.Search ?? "");
  const latestQuery = useRef(queryParams.Search ?? "");
  const latestChange = useRef(onQueryChange);

  useEffect(() => {
    latestQuery.current = queryParams.Search ?? "";
    latestChange.current = onQueryChange;
  }, [queryParams.Search, onQueryChange]);

  useEffect(() => {
    setSearchInput(queryParams.Search ?? "");
  }, [queryParams.Search]);

  useEffect(() => {
    const handle = setTimeout(() => {
      if (latestQuery.current !== searchInput) {
        latestChange.current({ Search: searchInput || undefined, Page: 1 });
      }
    }, 300);
    return () => clearTimeout(handle);
  }, [searchInput]);

  const ALL_VALUE = "all";

  function triggerSearchNow() {
    onQueryChange({ Search: searchInput || undefined, Page: 1 });
  }

  const ascDesc = queryParams.SortDirection ?? "asc";

  function toggleAscDesc() {
    onQueryChange({
      SortDirection: ascDesc === "asc" ? "desc" : "asc",
      Page: 1,
    });
  }

  const statusValue = queryParams.Status !== undefined ? String(queryParams.Status) : ALL_VALUE;
  const priorityValue =
    queryParams.Priority !== undefined ? String(queryParams.Priority) : ALL_VALUE;
  const sortByValue = queryParams.SortBy ?? TaskAllowedSortFields.CreatedAt;

  return (
    <div className="grid grid-cols-2 gap-2 md:ml-1 md:flex md:flex-wrap">
      <Field className="w-full max-md:col-span-2 md:max-w-72">
        <FieldLabel>Buscar</FieldLabel>
        <ButtonGroup>
          <Input
            placeholder="Buscar..."
            className="w-full"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === "Enter") triggerSearchNow();
            }}
          />
          <Button variant="outline" aria-label="Buscar" onClick={triggerSearchNow}>
            <HugeiconsIcon icon={Search01Icon} strokeWidth={2} />
          </Button>
        </ButtonGroup>
      </Field>

      {showProjectFilter && (
        <ProjectFilter
          value={queryParams.ProjectId}
          onValueChange={(ProjectId) => onQueryChange({ ProjectId, Page: 1 })}
        />
      )}

      <Field className="w-full min-w-0 md:max-w-48">
        <FieldLabel>Estatus</FieldLabel>
        <ButtonGroup>
          <Select
            value={statusValue}
            onValueChange={(value) => {
              onQueryChange({
                Status: value === ALL_VALUE ? undefined : Number(value),
                Page: 1,
              });
            }}
          >
            <SelectTrigger className="w-full">
              <SelectValue placeholder="Todos">
                {(value: string) =>
                  value === ALL_VALUE ? "Todos" : (statusLabels[Number(value)] ?? "Todos")
                }
              </SelectValue>
            </SelectTrigger>
            <SelectContent alignItemWithTrigger>
              <SelectGroup>
                <SelectItem value={ALL_VALUE}>Todos</SelectItem>
                {taskBoardStatuses.map((status) => (
                  <SelectItem key={status} value={String(status)}>
                    {statusLabels[status]}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        </ButtonGroup>
      </Field>

      <Field className="w-full min-w-0 md:max-w-48">
        <FieldLabel>Prioridad</FieldLabel>
        <ButtonGroup>
          <Select
            value={priorityValue}
            onValueChange={(value) => {
              onQueryChange({
                Priority: value === ALL_VALUE ? undefined : Number(value),
                Page: 1,
              });
            }}
          >
            <SelectTrigger className="w-full">
              <SelectValue placeholder="Todas">
                {(value: string) =>
                  value === ALL_VALUE ? "Todas" : (priorityLabels[Number(value)] ?? "Todas")
                }
              </SelectValue>
            </SelectTrigger>
            <SelectContent alignItemWithTrigger>
              <SelectGroup>
                <SelectItem value={ALL_VALUE}>Todas</SelectItem>
                {Object.entries(priorityLabels).map(([key, label]) => (
                  <SelectItem key={key} value={key}>
                    {label}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        </ButtonGroup>
      </Field>

      <Field className="w-full min-w-0 max-md:col-span-2 md:max-w-60">
        <FieldLabel>Ordenar por</FieldLabel>
        <ButtonGroup>
          <Select
            value={sortByValue}
            onValueChange={(value) => {
              onQueryChange({ SortBy: value as TaskAllowedSortFields, Page: 1 });
            }}
          >
            <SelectTrigger className="w-full min-w-0">
              <SelectValue placeholder="Fecha de creación" className="text-black">
                {(value: string) => taskSortFieldLabels[value]}
              </SelectValue>
            </SelectTrigger>
            <SelectContent alignItemWithTrigger>
              <SelectGroup>
                {Object.entries(taskSortFieldLabels).map(([key, label]) => (
                  <SelectItem key={key} value={key}>
                    {label}
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>

          <Tooltip>
            <TooltipTrigger
              render={
                <Button
                  variant="outline"
                  size="icon"
                  aria-label={ascDesc === "asc" ? "Orden ascendente" : "Orden descendente"}
                  onClick={toggleAscDesc}
                >
                  <HugeiconsIcon
                    icon={ascDesc === "asc" ? Sorting02Icon : Sorting01Icon}
                    strokeWidth={2}
                  />
                </Button>
              }
            />
            <TooltipContent>
              <p>{ascDesc === "asc" ? "Menor a mayor" : "Mayor a menor"}</p>
            </TooltipContent>
          </Tooltip>
        </ButtonGroup>
      </Field>
    </div>
  );
}
