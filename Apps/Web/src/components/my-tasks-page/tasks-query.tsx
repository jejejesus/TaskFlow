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
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { HugeiconsIcon } from "@hugeicons/react";
import { Search01Icon, Sorting01Icon, Sorting02Icon } from "@hugeicons/core-free-icons";
import { priorityLabels, taskSortFieldLabels } from "@/lib/util/constants";
import { toStatusRequest } from "@/lib/api/statuses";
import {
  ASSIGNED_TO_ME,
  TaskAllowedSortFields,
  UNASSIGNED,
  type TaskListQuery,
} from "@/lib/api/tasks";
import { useStatusOptions } from "@/hooks/use-status-options";
import { StatusLabel } from "@/components/status-label";
import AssigneeFilter from "./assignee-filter";
import ProjectFilter from "./project-filter";

export function QueryTasks({
  queryParams,
  projectId,
  showAssignee,
  reloadKey,
  onQueryChange,
}: {
  queryParams: TaskListQuery;
  /** Proyecto de la página; sin él, se puede filtrar por proyecto. */
  projectId?: string;
  /** En un proyecto personal todas las tareas son de su dueño. */
  showAssignee: boolean;
  reloadKey: number;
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

  const { options: statusOptions, error: statusError } = useStatusOptions(
    projectId ?? queryParams.ProjectId,
    reloadKey,
  );
  const statusValue =
    queryParams.StatusId ??
    (queryParams.Status !== undefined ? String(queryParams.Status) : ALL_VALUE);
  const statusWasDeleted =
    queryParams.StatusId !== undefined &&
    statusOptions !== null &&
    !statusOptions.some((option) => option.value === queryParams.StatusId);

  useEffect(() => {
    if (statusWasDeleted) latestChange.current({ StatusId: undefined, Page: 1 });
  }, [statusWasDeleted]);

  const priorityValue =
    queryParams.Priority !== undefined ? String(queryParams.Priority) : ALL_VALUE;
  const sortByValue = queryParams.SortBy ?? TaskAllowedSortFields.CreatedAt;

  return (
    <div className="grid grid-cols-2 gap-2 md:ml-1 md:flex md:flex-wrap">
      <Field className="w-full max-md:col-span-2 md:max-w-72">
        <FieldLabel>Buscar</FieldLabel>
        <ButtonGroup>
          <Input
            placeholder="Título o identificador"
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

      {projectId === undefined && (
        <ProjectFilter
          value={queryParams.ProjectId}
          onValueChange={(ProjectId) =>
            // Cada proyecto tiene sus propios estatus e integrantes.
            onQueryChange({
              ProjectId,
              Status: undefined,
              StatusId: undefined,
              Assignee:
                queryParams.Assignee === ASSIGNED_TO_ME || queryParams.Assignee === UNASSIGNED
                  ? queryParams.Assignee
                  : undefined,
              Page: 1,
            })
          }
        />
      )}

      <Field className="w-full min-w-0 md:max-w-48">
        <FieldLabel>Estatus</FieldLabel>
        <ButtonGroup>
          <Select
            value={statusValue}
            onValueChange={(value) => {
              onQueryChange({
                Status: undefined,
                StatusId: undefined,
                ...toQueryStatus(value),
                Page: 1,
              });
            }}
          >
            <SelectTrigger className="w-full">
              <SelectValue placeholder="Todos">
                {(value: string) => {
                  const option = statusOptions?.find((item) => item.value === value);
                  return option ? <StatusLabel {...option} /> : "Todos";
                }}
              </SelectValue>
            </SelectTrigger>
            <SelectContent alignItemWithTrigger>
              <SelectGroup>
                <SelectItem value={ALL_VALUE}>Todos</SelectItem>
                {statusOptions?.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    <StatusLabel {...option} />
                  </SelectItem>
                ))}
              </SelectGroup>
            </SelectContent>
          </Select>
        </ButtonGroup>
        {statusError && <FieldError>No se pudieron cargar los estatus. {statusError}</FieldError>}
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

      {showAssignee && (
        <AssigneeFilter
          projectId={projectId ?? queryParams.ProjectId}
          reloadKey={reloadKey}
          value={queryParams.Assignee}
          onValueChange={(Assignee) => onQueryChange({ Assignee, Page: 1 })}
        />
      )}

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

function toQueryStatus(value: string | null): Pick<TaskListQuery, "Status" | "StatusId"> {
  const request = toStatusRequest(value);
  if (!request) return {};
  return "statusId" in request ? { StatusId: request.statusId } : { Status: request.status };
}
