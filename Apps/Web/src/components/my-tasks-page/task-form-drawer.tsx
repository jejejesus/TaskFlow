"use client";

import { useEffect, useRef, useState, type SubmitEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { listProjectsForTask, saveTask } from "@/actions/tasks-actions";
import DatePicker from "@/components/date-picker";
import { StatusLabel } from "@/components/status-label";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Drawer,
  DrawerClose,
  DrawerContent,
  DrawerDescription,
  DrawerFooter,
  DrawerHeader,
  DrawerTitle,
} from "@/components/ui/drawer";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
  FieldLegend,
  FieldSet,
  FieldTitle,
} from "@/components/ui/field";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { Switch } from "@/components/ui/switch";
import { toast } from "@/components/ui/toast";
import { useCustomFields, useMovePreview } from "@/hooks/use-custom-fields";
import { useIsMobile } from "@/hooks/use-mobile";
import { useProjectAssignees } from "@/hooks/use-project-assignees";
import { useOpenKey } from "@/hooks/use-open-key";
import { useProjectLists } from "@/hooks/use-project-lists";
import { useRealtimeEvents, useRefreshHold } from "@/hooks/use-realtime";
import { useStatusOptions } from "@/hooks/use-status-options";
import { findEquivalentStatus, getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import type { ProjectResponse } from "@/lib/api/projects";
import {
  TASK_DESCRIPTION_MAX_LENGTH,
  TASK_TITLE_MAX_LENGTH,
  TaskCurrentStatus,
  TaskPriority,
  type ParentTask,
  type TaskResponse,
} from "@/lib/api/tasks";
import { priorityLabels } from "@/lib/util/constants";
import { parseDraft, toDraft, type FieldDraft } from "@/lib/util/custom-fields";
import { getStatusWarning } from "@/lib/util/status-warning";
import AssigneesField from "./assignees-field";
import CustomFieldInput, { getFieldInputId } from "./custom-fields/custom-field-input";
import LostFieldsAlert from "./custom-fields/lost-fields-alert";
import MentionInput from "./mentions/mention-input";
import MentionTextarea from "./mentions/mention-textarea";
import StatusWarningPopover from "./status-warning-popover";

const NO_PROJECT = "none";
const NO_LIST = "none";

const priorityOptions = Object.entries(priorityLabels).map(([value, label]) => ({ value, label }));

/** Drawer para crear (`task` null) o editar una tarea. */
export default function TaskFormDrawer({
  open,
  onOpenChange,
  task,
  defaultProject,
  defaultListId,
  parent,
  assignToMe = false,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  task: TaskResponse | null;
  defaultProject?: Pick<ProjectResponse, "id" | "name">;
  /** Lista de `defaultProject` con la que empieza una tarea nueva. */
  defaultListId?: string;
  /** Tarea principal de una subtarea nueva. */
  parent?: ParentTask;
  /** Una tarea nueva empieza asignada a la persona, para que aparezca entre las suyas. */
  assignToMe?: boolean;
  /** Con "Crear otra", se llama por cada tarea y el formulario sigue abierto. */
  onSaved: (task: TaskResponse) => void;
}) {
  const isMobile = useIsMobile();
  const formKey = useOpenKey(open);
  useRefreshHold(open);
  const [saving, setSaving] = useState(false);
  const shownParent = task ? getParent(task) : (parent ?? null);
  const noun = shownParent ? "subtarea" : "tarea";

  return (
    <Drawer
      open={open}
      onOpenChange={(next) => {
        if (!saving) onOpenChange(next);
      }}
      swipeDirection={isMobile ? "down" : "right"}
    >
      <DrawerContent initialFocus={task ? undefined : getTitleInput}>
        <DrawerHeader>
          <DrawerTitle>{task ? `Editar ${noun}` : `Nueva ${noun}`}</DrawerTitle>
          <DrawerDescription>
            {task
              ? `Actualiza los datos de la ${noun}.`
              : `Completa los datos para crear una nueva ${noun}.`}
          </DrawerDescription>
        </DrawerHeader>
        <TaskFormSession
          key={formKey}
          task={task}
          defaultProject={defaultProject}
          defaultListId={defaultListId}
          parent={shownParent}
          assignToMe={assignToMe && !task}
          saving={saving}
          onSavingChange={setSaving}
          onClose={() => onOpenChange(false)}
          onSaved={onSaved}
        />
      </DrawerContent>
    </Drawer>
  );
}

type TaskFormProps = {
  task: TaskResponse | null;
  defaultProject?: Pick<ProjectResponse, "id" | "name">;
  /** Lista de `defaultProject` con la que empieza una tarea nueva. */
  defaultListId?: string;
  parent: ParentTask | null;
  assignToMe: boolean;
  saving: boolean;
  onSavingChange: (saving: boolean) => void;
  onClose: () => void;
  onSaved: (task: TaskResponse) => void;
};

/** Lo que pasa mientras el drawer está abierto. Con "Crear otra", son varios formularios. */
function TaskFormSession({ onSaved, ...props }: TaskFormProps) {
  const { task, parent, onClose } = props;
  const [another, setAnother] = useState(false);
  const [created, setCreated] = useState<TaskResponse | null>(null);
  const canCreateAnother = !task && !parent;

  useEffect(() => {
    if (created) getTitleInput()?.focus();
  }, [created]);

  return (
    <TaskForm
      key={created?.id}
      {...props}
      {...(created && {
        defaultProject: created.projectId
          ? { id: created.projectId, name: created.projectName ?? "Proyecto actual" }
          : undefined,
        defaultListId: created.listId ?? undefined,
      })}
      created={created}
      another={canCreateAnother ? { value: another, onValueChange: setAnother } : undefined}
      onSaved={(saved) => {
        if (canCreateAnother && another) setCreated(saved);
        else onClose();
        onSaved(saved);
      }}
    />
  );
}

function TaskForm({
  task,
  defaultProject,
  defaultListId,
  parent,
  assignToMe,
  saving,
  onSavingChange,
  created,
  another,
  onClose,
  onSaved,
}: TaskFormProps & {
  /** La que se acaba de crear en este mismo drawer. */
  created: TaskResponse | null;
  /** Opción "Crear otra". Falta donde no se ofrece. */
  another?: { value: boolean; onValueChange: (value: boolean) => void };
}) {
  const router = useRouter();
  const source = task ?? parent;
  const initialProject = source
    ? source.projectId
      ? { id: source.projectId, name: source.projectName ?? "Proyecto actual" }
      : undefined
    : defaultProject;
  const [title, setTitle] = useState(task?.title ?? "");
  const [description, setDescription] = useState(task?.description ?? "");
  const [projectId, setProjectId] = useState(initialProject?.id ?? NO_PROJECT);
  // La lista solo vale para el proyecto donde se eligió.
  const [chosenList, setChosenList] = useState({
    projectId: initialProject?.id ?? NO_PROJECT,
    listId: (task ? task.listId : defaultListId) ?? null,
  });
  const [priority, setPriority] = useState<TaskPriority>(task?.priority ?? TaskPriority.Medium);
  // Sin una elección, se muestra el que asignará la API y no se envía ninguno.
  const [chosenStatus, setChosenStatus] = useState<StatusOption | null>(null);
  // Sin una elección, se muestran los actuales y no se envía ninguno.
  const [chosenAssignees, setChosenAssignees] = useState<string[] | null>(null);
  const [dueDate, setDueDate] = useState<Date | undefined>(
    task?.dueDate ? new Date(task.dueDate) : undefined,
  );
  const [projects, setProjects] = useState<ProjectResponse[] | null>(null);
  const [projectsError, setProjectsError] = useState<string | null>(null);
  // Solo los campos personalizados que se cambiaron aquí, por su id. Los demás no se envían.
  const [fieldDrafts, setFieldDrafts] = useState<Record<string, FieldDraft>>({});
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [fieldsKey, setFieldsKey] = useState(0);
  const [titleError, setTitleError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const submitRef = useRef<HTMLButtonElement>(null);
  const [warningOpen, setWarningOpen] = useState(false);
  const [changedByOthers, setChangedByOthers] = useState(false);

  useRealtimeEvents((event) => {
    if (task && !saving && event.type === "task" && event.taskId === task.id) {
      setChangedByOthers(true);
    }
    if (event.type === "project" && event.projectId === projectId) {
      setFieldsKey((current) => current + 1);
    }
  });

  useEffect(() => {
    let ignore = false;

    void listProjectsForTask()
      .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
      .then((result) => {
        if (ignore) return;
        if (result.ok) setProjects(result.data);
        else setProjectsError(result.error);
      });

    return () => {
      ignore = true;
    };
  }, []);

  const projectOptions = [
    { value: NO_PROJECT, label: "Sin proyecto" },
    ...(projects ?? []).map((project) => ({
      value: project.id,
      label: project.teamName ? `${project.name} · ${project.teamName}` : project.name,
    })),
  ];
  // Conserva el proyecto inicial mientras carga la lista, o si no se pudo cargar.
  if (initialProject && !projectOptions.some((option) => option.value === initialProject.id)) {
    projectOptions.push({ value: initialProject.id, label: initialProject.name });
  }

  // Solo se puede mencionar en las tareas de un proyecto de equipo.
  const teamId = projects?.find((project) => project.id === projectId)?.teamId ?? null;

  const { lists, error: listsError } = useProjectLists(projectId === NO_PROJECT ? null : projectId);
  const listOptions = [
    { value: NO_LIST, label: "Sin lista" },
    ...(lists ?? []).map((list) => ({ value: list.id, label: list.name })),
  ];
  const chosenListId = chosenList.projectId === projectId ? chosenList.listId : null;
  // Si la lista se eliminó mientras tanto, la tarea queda sin lista.
  const listId =
    lists === null || lists.some((list) => list.id === chosenListId) ? chosenListId : null;

  const { options: statusOptions, error: statusError } = useStatusOptions(
    projectId === NO_PROJECT ? null : projectId,
  );
  const shownStatus =
    statusOptions &&
    findEquivalentStatus(
      statusOptions,
      chosenStatus ??
        (task ? getTaskStatus(task) : { value: "", name: "", group: TaskCurrentStatus.Todo }),
    );

  const { data: assignable, error: assigneesError } = useProjectAssignees(
    projectId === NO_PROJECT ? null : projectId,
  );
  const initialAssignees = assignToMe && assignable ? [assignable.currentUserId] : null;
  const assigneeIds =
    chosenAssignees ?? initialAssignees ?? task?.assignees.map((assignee) => assignee.userId) ?? [];
  // Al cambiar de proyecto solo quedan quienes también son asignables en el nuevo.
  const shownAssignees =
    assignable?.members?.filter((member) => assigneeIds.includes(member.userId)) ?? null;

  const { fields: customFields, error: fieldsError } = useCustomFields(
    projectId === NO_PROJECT ? null : projectId,
    fieldsKey,
  );
  const isMoving = task !== null && projectId !== (task.projectId ?? NO_PROJECT);
  const mayLoseFields = isMoving && (task.customFields.length > 0 || task.subtaskCount > 0);
  const move = useMovePreview(
    mayLoseFields ? task.id : null,
    projectId === NO_PROJECT ? null : projectId,
  );
  const savedFields = (isMoving ? move.preview?.customFields : task?.customFields) ?? [];
  const shownFields = (customFields ?? []).map((field) => ({
    field,
    draft:
      fieldDrafts[field.id] ??
      toDraft(
        field,
        savedFields.find((value) => value.fieldId === field.id),
      ),
  }));

  /** Marca los campos que no son válidos y lleva al primero. */
  function validateFields() {
    const errors: Record<string, string> = {};
    for (const { field, draft } of shownFields) {
      const parsed = parseDraft(field, draft);
      if ("error" in parsed) errors[field.id] = parsed.error;
    }
    setFieldErrors(errors);

    const invalid = shownFields.find(({ field }) => errors[field.id]);
    if (invalid) document.getElementById(getFieldInputId(invalid.field))?.focus();
    return !invalid;
  }

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving || move.loading) return;

    if (!title.trim()) {
      setTitleError("El título es obligatorio.");
      document.getElementById("task-title")?.focus();
      return;
    }

    if (!validateFields()) return;

    if (task && chosenStatus && shownStatus && getStatusWarning(task, shownStatus.group)) {
      setWarningOpen(true);
      return;
    }

    void save();
  }

  async function save() {
    onSavingChange(true);
    setError(null);
    try {
      const result = await saveTask(
        task?.id ?? null,
        {
          title,
          description,
          priority,
          dueDate: dueDate?.toISOString() ?? null,
          // El proyecto y la lista de una subtarea son los de su tarea principal.
          projectId: parent || projectId === NO_PROJECT ? null : projectId,
          listId: parent ? null : listId,
          parentTaskId: parent?.id ?? null,
          assigneeIds:
            (chosenAssignees ?? initialAssignees) && shownAssignees
              ? shownAssignees.map((member) => member.userId)
              : undefined,
          customFields: customFields
            ?.filter((field) => field.id in fieldDrafts)
            .map((field) => {
              const parsed = parseDraft(field, fieldDrafts[field.id]);
              return { fieldId: field.id, value: "value" in parsed ? parsed.value : null };
            }),
        },
        chosenStatus && shownStatus ? shownStatus.value : null,
      );
      if (!result.ok) {
        setError(result.error);
        return;
      }
      // Si el drawer sigue abierto taparía el aviso, así que la confirmación va en el formulario.
      if (!another?.value) notifySaved(result.data);
      onSaved(result.data);
    } catch {
      setError("No se pudo conectar con el servidor.");
    } finally {
      onSavingChange(false);
    }
  }

  function notifySaved(saved: TaskResponse) {
    const id = toast.add({
      title: `${parent ? "Subtarea" : "Tarea"} ${task ? "actualizada" : "creada"}`,
      description: saved.title,
      type: "success",
      actionProps:
        task || parent
          ? undefined
          : {
              children: "Ver tarea",
              onClick: () => {
                toast.close(id);
                router.push(`/tasks/${saved.id}`);
              },
            },
    });
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="flex min-h-0 flex-1 flex-col">
      <div className="min-h-0 flex-1 overflow-y-auto px-4 py-1">
        <FieldGroup>
          {error && (
            <Alert variant="destructive" role="alert">
              <AlertTitle>No se pudo guardar la tarea</AlertTitle>
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          )}

          {created && (
            <Alert role="status">
              <AlertTitle>Tarea creada</AlertTitle>
              <AlertDescription>
                <span className="wrap-anywhere">{created.title}</span>{" "}
                <Link href={`/tasks/${created.id}`} onClick={onClose}>
                  Ver tarea
                </Link>
              </AlertDescription>
            </Alert>
          )}

          {task && changedByOthers && (
            <Alert role="status">
              <AlertTitle>Hay cambios en esta {parent ? "subtarea" : "tarea"}</AlertTitle>
              <AlertDescription>
                Si guardas, se reemplazarán con lo que ves aquí.{" "}
                <a href={`/tasks/${task.id}`} target="_blank">
                  Ver los cambios en otra pestaña
                </a>
              </AlertDescription>
            </Alert>
          )}

          <Field data-invalid={titleError ? true : undefined}>
            <FieldLabel htmlFor="task-title">
              Título <span className="text-destructive">*</span>
            </FieldLabel>
            <MentionInput
              id="task-title"
              value={title}
              onValueChange={(value) => {
                setTitle(value);
                setTitleError(null);
              }}
              teamId={teamId}
              maxLength={TASK_TITLE_MAX_LENGTH}
              required
              aria-invalid={titleError ? true : undefined}
              aria-describedby={titleError ? "task-title-error" : undefined}
              disabled={saving}
            />
            {titleError && <FieldError id="task-title-error">{titleError}</FieldError>}
          </Field>

          <Field>
            <FieldLabel htmlFor="task-description">Descripción</FieldLabel>
            <MentionTextarea
              id="task-description"
              value={description}
              onValueChange={setDescription}
              teamId={teamId}
              maxLength={TASK_DESCRIPTION_MAX_LENGTH}
              className="min-h-24"
              disabled={saving}
            />
          </Field>

          {parent ? (
            <Field>
              <FieldTitle>Tarea principal</FieldTitle>
              <p className="wrap-anywhere">{parent.title}</p>
              <FieldDescription>
                La subtarea está en su mismo proyecto
                {parent.listName ? ` y en la lista "${parent.listName}"` : ""}.
              </FieldDescription>
            </Field>
          ) : (
            <>
              <Field>
                <FieldLabel htmlFor="task-project">Proyecto</FieldLabel>
                <Select
                  items={projectOptions}
                  value={projectId}
                  onValueChange={(value) => setProjectId(value ?? NO_PROJECT)}
                  disabled={saving}
                >
                  <SelectTrigger id="task-project" className="w-full">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectGroup>
                      {projectOptions.map((option) => (
                        <SelectItem key={option.value} value={option.value}>
                          <span className="pr-6 wrap-anywhere whitespace-normal">
                            {option.label}
                          </span>
                        </SelectItem>
                      ))}
                    </SelectGroup>
                  </SelectContent>
                </Select>
                {projectsError && (
                  <FieldError>No se pudieron cargar los proyectos. {projectsError}</FieldError>
                )}
              </Field>

              {move.preview && <LostFieldsAlert fields={move.preview.lostFields} />}
              {move.error && (
                <FieldError>
                  No se pudo revisar qué campos se conservan al mover la tarea. {move.error}
                </FieldError>
              )}

              {lists !== null && lists.length > 0 && (
                <Field>
                  <FieldLabel htmlFor="task-list">Lista</FieldLabel>
                  <Select
                    items={listOptions}
                    value={listId ?? NO_LIST}
                    onValueChange={(value) =>
                      setChosenList({
                        projectId,
                        listId: !value || value === NO_LIST ? null : value,
                      })
                    }
                    disabled={saving}
                  >
                    <SelectTrigger id="task-list" className="w-full">
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectGroup>
                        {listOptions.map((option) => (
                          <SelectItem key={option.value} value={option.value}>
                            <span className="pr-6 wrap-anywhere whitespace-normal">
                              {option.label}
                            </span>
                          </SelectItem>
                        ))}
                      </SelectGroup>
                    </SelectContent>
                  </Select>
                </Field>
              )}
              {listsError && (
                <FieldError>No se pudieron cargar las listas. {listsError}</FieldError>
              )}
            </>
          )}

          {assignable?.members && shownAssignees && (
            <AssigneesField
              members={assignable.members}
              currentUserId={assignable.currentUserId}
              value={shownAssignees}
              onValueChange={(members) =>
                setChosenAssignees(members.map((member) => member.userId))
              }
              disabled={saving}
            />
          )}
          {assigneesError && (
            <FieldError>No se pudieron cargar los integrantes. {assigneesError}</FieldError>
          )}

          <Field>
            <FieldLabel htmlFor="task-status">Estatus</FieldLabel>
            <Select
              value={shownStatus?.value ?? null}
              onValueChange={(value) => {
                // Al cambiar de proyecto, el Select avisa null porque sus opciones desaparecen.
                const status = statusOptions?.find((option) => option.value === value);
                if (status) setChosenStatus(status);
              }}
              disabled={saving || !shownStatus}
            >
              <SelectTrigger id="task-status" className="w-full">
                <SelectValue>
                  {shownStatus ? (
                    <StatusLabel {...shownStatus} />
                  ) : statusError ? (
                    "No disponible"
                  ) : (
                    "Cargando estatus..."
                  )}
                </SelectValue>
              </SelectTrigger>
              <SelectContent>
                <SelectGroup>
                  {statusOptions?.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      <StatusLabel {...option} />
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
            {statusError && (
              <FieldError>No se pudieron cargar los estatus. {statusError}</FieldError>
            )}
          </Field>

          <Field>
            <FieldLabel htmlFor="task-priority">Prioridad</FieldLabel>
            <Select
              items={priorityOptions}
              value={String(priority)}
              onValueChange={(value) => setPriority(Number(value))}
              disabled={saving}
            >
              <SelectTrigger id="task-priority" className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectGroup>
                  {priorityOptions.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>

          <Field>
            <FieldLabel htmlFor="task-due-date">Vencimiento</FieldLabel>
            <DatePicker
              id="task-due-date"
              value={dueDate}
              onValueChange={setDueDate}
              emptyLabel="Sin fecha límite"
              clearLabel="Quitar fecha límite"
              disabled={saving}
            />
          </Field>

          {shownFields.length > 0 && (
            <FieldSet>
              <FieldLegend>Campos del proyecto</FieldLegend>
              {shownFields.map(({ field, draft }) => (
                <CustomFieldInput
                  key={field.id}
                  field={field}
                  draft={draft}
                  onDraftChange={(next) => {
                    setFieldDrafts((current) => ({ ...current, [field.id]: next }));
                    setFieldErrors((current) => ({ ...current, [field.id]: "" }));
                  }}
                  people={assignable?.people ?? null}
                  error={fieldErrors[field.id]}
                  disabled={saving}
                />
              ))}
            </FieldSet>
          )}
          {fieldsError && (
            <FieldError>No se pudieron cargar los campos del proyecto. {fieldsError}</FieldError>
          )}
        </FieldGroup>
      </div>

      <DrawerFooter className="flex-row items-center justify-end">
        {another && (
          <Field orientation="horizontal" className="mr-auto w-auto">
            <Switch
              id="task-create-another"
              checked={another.value}
              onCheckedChange={another.onValueChange}
              disabled={saving}
            />
            <FieldLabel htmlFor="task-create-another">Crear otra</FieldLabel>
          </Field>
        )}
        <DrawerClose render={<Button type="button" variant="outline" disabled={saving} />}>
          Cancelar
        </DrawerClose>
        <Button ref={submitRef} type="submit" disabled={saving || move.loading}>
          {saving && <Spinner />}
          {saving
            ? "Guardando..."
            : task
              ? "Guardar cambios"
              : `Crear ${parent ? "subtarea" : "tarea"}`}
        </Button>
      </DrawerFooter>
      {task && (
        <StatusWarningPopover
          task={task}
          group={shownStatus?.group}
          open={warningOpen}
          onOpenChange={setWarningOpen}
          anchor={submitRef}
          side="top"
          onConfirmed={() => void save()}
        />
      )}
    </form>
  );
}

function getTitleInput() {
  return document.getElementById("task-title");
}

/** El proyecto y la lista de una subtarea son los de su tarea principal. */
function getParent(task: TaskResponse): ParentTask | null {
  if (!task.parentTaskId) return null;
  const { projectId, projectName, listId, listName } = task;
  return {
    id: task.parentTaskId,
    title: task.parentTaskTitle ?? "",
    projectId,
    projectName,
    listId,
    listName,
  };
}
