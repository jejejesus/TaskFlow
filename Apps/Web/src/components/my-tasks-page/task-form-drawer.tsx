"use client";

import { listProjectsForTask, saveTask } from "@/actions/tasks-actions";
import { StatusLabel } from "@/components/status-label";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { ButtonGroup } from "@/components/ui/button-group";
import { Calendar } from "@/components/ui/calendar";
import {
    Drawer,
    DrawerClose,
    DrawerContent,
    DrawerDescription,
    DrawerFooter,
    DrawerHeader,
    DrawerTitle,
} from "@/components/ui/drawer";
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel, FieldTitle } from "@/components/ui/field";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { useIsMobile } from "@/hooks/use-mobile";
import { useOpenKey } from "@/hooks/use-open-key";
import { useProjectAssignees } from "@/hooks/use-project-assignees";
import { useProjectLists } from "@/hooks/use-project-lists";
import { useStatusOptions } from "@/hooks/use-status-options";
import type { ProjectResponse } from "@/lib/api/projects";
import { findEquivalentStatus, getTaskStatus, type StatusOption } from "@/lib/api/statuses";
import {
    TASK_DESCRIPTION_MAX_LENGTH,
    TASK_TITLE_MAX_LENGTH,
    TaskCurrentStatus,
    TaskPriority,
    leavesOpenSubtasks,
    type ParentTask,
    type TaskResponse,
} from "@/lib/api/tasks";
import { priorityLabels } from "@/lib/util/constants";
import { Calendar03Icon, Cancel01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { useParams } from "next/navigation";
import { useEffect, useRef, useState, type SubmitEvent } from "react";
import { es } from "react-day-picker/locale";
import AssigneesField from "./assignees-field";
import FinishTaskPopover from "./finish-task-popover";
import MentionInput from "./mentions/mention-input";
import MentionTextarea from "./mentions/mention-textarea";

const NO_PROJECT = "none";
const NO_LIST = "none";

const priorityOptions = Object.entries(priorityLabels).map(([value, label]) => ({ value, label }));

const dateFormat = new Intl.DateTimeFormat("es-MX", {
    day: "numeric",
    month: "long",
    year: "numeric",
});

/** Drawer para crear (`task` null) o editar una tarea. */
export default function TaskFormDrawer({
    open,
    onOpenChange,
    task,
    defaultProject,
    defaultListId,
    parent,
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
    onSaved: () => void;
}) {
    const isMobile = useIsMobile();
    const formKey = useOpenKey(open);
    const [saving, setSaving] = useState(false);
    // La tarea ya se creó y el drawer sigue abierto.
    const [isSaved, setIsSaved] = useState(false);
    // Cambia para vaciar el formulario sin cerrar el drawer.
    const [resetCount, setResetCount] = useState(0);
    const shownParent = task ? getParent(task) : (parent ?? null);
    const noun = shownParent ? "subtarea" : "tarea";
    const params = useParams<{ id: string }>();

    useEffect(() => {
        console.log("TaskFormDrawer params.id:", params?.id);
    }, [open]);

    return (
        <Drawer
            open={open}
            onOpenChange={next => {
                if (saving) return;
                if (!next) setIsSaved(false);
                onOpenChange(next);
            }}
            swipeDirection={isMobile ? "down" : "right"}
        >
            <DrawerContent>
                <DrawerHeader>
                    <DrawerTitle>{task ? `Editar ${noun}` : `Nueva ${noun}`}</DrawerTitle>
                    <DrawerDescription>
                        {task
                            ? `Actualiza los datos de la ${noun}.`
                            : `Completa los datos para crear una nueva ${noun}.`}
                    </DrawerDescription>
                </DrawerHeader>
                <TaskForm
                    key={`${formKey}-${resetCount}`}
                    task={task}
                    defaultProject={defaultProject}
                    defaultListId={defaultListId}
                    parent={shownParent}
                    saving={saving}
                    onSavingChange={setSaving}
                    isSaved={isSaved}
                    onCreateAnother={() => {
                        setIsSaved(false);
                        setResetCount(count => count + 1);
                    }}
                    onSaved={() => {
                        onSaved();
                        // Al crear desde una ruta sin id, queda abierto para poder crear otra.
                        if (task || params?.id != null) onOpenChange(false);
                        else setIsSaved(true);
                    }}
                />
            </DrawerContent>
        </Drawer>
    );
}

function TaskForm({
    task,
    defaultProject,
    defaultListId,
    parent,
    saving,
    onSavingChange,
    onSaved,
    isSaved,
    onCreateAnother,
}: {
    task: TaskResponse | null;
    defaultProject?: Pick<ProjectResponse, "id" | "name">;
    /** Lista de `defaultProject` con la que empieza una tarea nueva. */
    defaultListId?: string;
    parent: ParentTask | null;
    saving: boolean;
    onSavingChange: (saving: boolean) => void;
    onSaved: () => void;
    isSaved: boolean;
    onCreateAnother: () => void;
}) {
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
    const [dueDate, setDueDate] = useState<Date | undefined>(task?.dueDate ? new Date(task.dueDate) : undefined);
    const [calendarOpen, setCalendarOpen] = useState(false);
    const [projects, setProjects] = useState<ProjectResponse[] | null>(null);
    const [projectsError, setProjectsError] = useState<string | null>(null);
    const [titleError, setTitleError] = useState<string | null>(null);
    const [error, setError] = useState<string | null>(null);
    const submitRef = useRef<HTMLButtonElement>(null);
    const [finishOpen, setFinishOpen] = useState(false);

    useEffect(() => {
        console.log("TaskForm useEffect isSaved:", isSaved);
    }, [isSaved]);

    useEffect(() => {
        let ignore = false;

        void listProjectsForTask()
            .catch(() => ({ ok: false as const, error: "No se pudo conectar con el servidor." }))
            .then(result => {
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
        ...(projects ?? []).map(project => ({
            value: project.id,
            label: project.teamName ? `${project.name} · ${project.teamName}` : project.name,
        })),
    ];
    // Conserva el proyecto inicial mientras carga la lista, o si no se pudo cargar.
    if (initialProject && !projectOptions.some(option => option.value === initialProject.id)) {
        projectOptions.push({ value: initialProject.id, label: initialProject.name });
    }

    // Solo se puede mencionar en las tareas de un proyecto de equipo.
    const teamId = projects?.find(project => project.id === projectId)?.teamId ?? null;

    const { lists, error: listsError } = useProjectLists(projectId === NO_PROJECT ? null : projectId);
    const listOptions = [
        { value: NO_LIST, label: "Sin lista" },
        ...(lists ?? []).map(list => ({ value: list.id, label: list.name })),
    ];
    const chosenListId = chosenList.projectId === projectId ? chosenList.listId : null;
    // Si la lista se eliminó mientras tanto, la tarea queda sin lista.
    const listId = lists === null || lists.some(list => list.id === chosenListId) ? chosenListId : null;

    const { options: statusOptions, error: statusError } = useStatusOptions(
        projectId === NO_PROJECT ? null : projectId,
    );
    const shownStatus =
        statusOptions &&
        findEquivalentStatus(
            statusOptions,
            chosenStatus ?? (task ? getTaskStatus(task) : { value: "", name: "", group: TaskCurrentStatus.Todo }),
        );

    const { data: assignable, error: assigneesError } = useProjectAssignees(
        projectId === NO_PROJECT ? null : projectId,
    );
    const assigneeIds = chosenAssignees ?? task?.assignees.map(assignee => assignee.userId) ?? [];
    // Al cambiar de proyecto solo quedan quienes también son asignables en el nuevo.
    const shownAssignees = assignable?.members?.filter(member => assigneeIds.includes(member.userId)) ?? null;

    function handleSubmit(event: SubmitEvent) {
        event.preventDefault();
        if (saving || isSaved) return;

        if (!title.trim()) {
            setTitleError("El título es obligatorio.");
            document.getElementById("task-title")?.focus();
            return;
        }

        if (task && chosenStatus && shownStatus && leavesOpenSubtasks(task, shownStatus.group)) {
            setFinishOpen(true);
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
                        chosenAssignees && shownAssignees ? shownAssignees.map(member => member.userId) : undefined,
                },
                chosenStatus && shownStatus ? shownStatus.value : null,
            );
            if (!result.ok) {
                setError(result.error);
                return;
            }
            toast.add({
                title: `${parent ? "Subtarea" : "Tarea"} ${task ? "actualizada" : "creada"}`,
                description: result.data.title,
                type: "success",
            });
            onSaved();
        } catch {
            setError("No se pudo conectar con el servidor.");
        } finally {
            onSavingChange(false);
        }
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

                    <Field data-invalid={titleError ? true : undefined}>
                        <FieldLabel htmlFor="task-title">
                            Título <span className="text-destructive">*</span>
                        </FieldLabel>
                        <MentionInput
                            id="task-title"
                            value={title}
                            onValueChange={value => {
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
                                    onValueChange={value => setProjectId(value ?? NO_PROJECT)}
                                    disabled={saving}
                                >
                                    <SelectTrigger id="task-project" className="w-full">
                                        <SelectValue />
                                    </SelectTrigger>
                                    <SelectContent>
                                        <SelectGroup>
                                            {projectOptions.map(option => (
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

                            {lists !== null && lists.length > 0 && (
                                <Field>
                                    <FieldLabel htmlFor="task-list">Lista</FieldLabel>
                                    <Select
                                        items={listOptions}
                                        value={listId ?? NO_LIST}
                                        onValueChange={value =>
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
                                                {listOptions.map(option => (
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
                            {listsError && <FieldError>No se pudieron cargar las listas. {listsError}</FieldError>}
                        </>
                    )}

                    {assignable?.members && shownAssignees && (
                        <AssigneesField
                            members={assignable.members}
                            currentUserId={assignable.currentUserId}
                            value={shownAssignees}
                            onValueChange={members => setChosenAssignees(members.map(member => member.userId))}
                            disabled={saving}
                        />
                    )}
                    {assigneesError && <FieldError>No se pudieron cargar los integrantes. {assigneesError}</FieldError>}

                    <Field>
                        <FieldLabel htmlFor="task-status">Estatus</FieldLabel>
                        <Select
                            value={shownStatus?.value ?? null}
                            onValueChange={value => {
                                // Al cambiar de proyecto, el Select avisa null porque sus opciones desaparecen.
                                const status = statusOptions?.find(option => option.value === value);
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
                                    {statusOptions?.map(option => (
                                        <SelectItem key={option.value} value={option.value}>
                                            <StatusLabel {...option} />
                                        </SelectItem>
                                    ))}
                                </SelectGroup>
                            </SelectContent>
                        </Select>
                        {statusError && <FieldError>No se pudieron cargar los estatus. {statusError}</FieldError>}
                    </Field>

                    <Field>
                        <FieldLabel htmlFor="task-priority">Prioridad</FieldLabel>
                        <Select
                            items={priorityOptions}
                            value={String(priority)}
                            onValueChange={value => setPriority(Number(value))}
                            disabled={saving}
                        >
                            <SelectTrigger id="task-priority" className="w-full">
                                <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                                <SelectGroup>
                                    {priorityOptions.map(option => (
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
                        <ButtonGroup>
                            <Popover open={calendarOpen} onOpenChange={setCalendarOpen}>
                                <PopoverTrigger
                                    id="task-due-date"
                                    disabled={saving}
                                    render={
                                        <Button
                                            type="button"
                                            variant="outline"
                                            className="flex-1 justify-start font-normal"
                                        />
                                    }
                                >
                                    <HugeiconsIcon icon={Calendar03Icon} strokeWidth={2} />
                                    {dueDate ? dateFormat.format(dueDate) : "Sin fecha límite"}
                                </PopoverTrigger>
                                <PopoverContent align="start" className="w-auto p-0">
                                    <Calendar
                                        mode="single"
                                        locale={es}
                                        selected={dueDate}
                                        defaultMonth={dueDate}
                                        onSelect={date => {
                                            setDueDate(date);
                                            setCalendarOpen(false);
                                        }}
                                    />
                                </PopoverContent>
                            </Popover>
                            {dueDate && (
                                <Button
                                    type="button"
                                    variant="outline"
                                    size="icon"
                                    aria-label="Quitar fecha límite"
                                    onClick={() => setDueDate(undefined)}
                                    disabled={saving}
                                >
                                    <HugeiconsIcon icon={Cancel01Icon} strokeWidth={2} />
                                </Button>
                            )}
                        </ButtonGroup>
                    </Field>
                </FieldGroup>
            </div>

            <DrawerFooter className="flex-row justify-end">
                <DrawerClose render={<Button type="button" variant="outline" disabled={saving} />}>
                    {isSaved ? "Cerrar" : "Cancelar"}
                </DrawerClose>
                {isSaved ? (
                    <Button key="another" type="button" onClick={onCreateAnother} disabled={saving}>
                        Crear otra {parent ? "subtarea" : "tarea"}
                    </Button>
                ) : (
                    <Button key="submit" ref={submitRef} type="submit" disabled={saving}>
                        {saving && <Spinner />}
                        {saving ? "Guardando..." : task ? "Guardar cambios" : `Crear ${parent ? "subtarea" : "tarea"}`}
                    </Button>
                )}
            </DrawerFooter>
            {task && (
                <FinishTaskPopover
                    task={task}
                    open={finishOpen}
                    onOpenChange={setFinishOpen}
                    anchor={submitRef}
                    side="top"
                    onConfirmed={() => void save()}
                />
            )}
        </form>
    );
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
