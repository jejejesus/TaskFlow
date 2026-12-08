"use client";

import {
  ProjectTemplate,
  projectTemplateDescriptions,
  projectTemplateLabels,
  type CreateProjectRequest,
  type ProjectResponse,
} from "@/lib/api/projects";
import {
  saveProjectAction,
  listTeamMembersAction,
  listTeamsAction,
} from "@/actions/data-actions";
import { SessionExpired } from "@/components/session-expired";
import { SubmitEvent, useEffect, useState } from "react";
import { toast } from "@/components/ui/toast";
import { TeamRole, type TeamMemberResponse, type TeamResponse } from "@/lib/api/teams";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Spinner } from "@/components/ui/spinner";
import { ColorPicker } from "@/components/ui/color-picker";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

export default function ProjectFormDialog({
  open,
  onOpenChange,
  project,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  project?: ProjectResponse | null;
  onSaved?: (project: ProjectResponse) => void;
}) {
  const isEditing = Boolean(project);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [color, setColor] = useState("");
  const [teamId, setTeamId] = useState("");
  const [key, setKey] = useState("");
  const [template, setTemplate] = useState<ProjectTemplate>(ProjectTemplate.Kanban);
  const [leadUserId, setLeadUserId] = useState("");
  const [teams, setTeams] = useState<TeamResponse[] | null>(null);
  const [members, setMembers] = useState<TeamMemberResponse[] | null>(null);

  useEffect(() => {
    if (!open) return;
    setSubmitting(false);
    setError(null);
    setExpired(false);
    if (project) {
      setName(project.name);
      setDescription(project.description ?? "");
      setColor(project.color ?? "#6366F1");
      setTeamId(project.teamId ?? "");
      setKey(project.key);
      setTemplate(project.template);
      setLeadUserId(project.leadUserId ?? "");
    } else {
      setName("");
      setDescription("");
      setColor("#6366F1");
      setTeamId("");
      setKey("");
      setTemplate(ProjectTemplate.Kanban);
      setLeadUserId("");
    }
  }, [open, project]);

  useEffect(() => {
    if (!open) return;
    let active = true;
    setTeams(null);
    listTeamsAction()
      .then((result) => {
        if (!active) return;
        if (result.success) {
          setTeams(result.data.filter((team) => team.currentUserRole !== TeamRole.Viewer));
        } else {
          setTeams([]);
        }
      })
      .catch(() => {
        if (active) setTeams([]);
      });
    return () => {
      active = false;
    };
  }, [open]);

  useEffect(() => {
    if (!open || !teamId) {
      setMembers([]);
      return;
    }
    let active = true;
    setMembers(null);
    listTeamMembersAction(teamId)
      .then((result) => {
        if (!active) return;
        setMembers(result.success ? result.data : []);
      })
      .catch(() => {
        if (active) setMembers([]);
      });
    return () => {
      active = false;
    };
  }, [open, teamId]);

  const teamOptions = [
    { value: "none", label: "Personal (solo yo)" },
    ...(teams ?? []).map((team) => ({ value: team.id, label: team.name })),
  ];

  const templateOptions = [
    ProjectTemplate.Kanban,
    ProjectTemplate.Scrum,
    ProjectTemplate.SimpleTaskManagement,
  ].map((value) => ({ value: String(value), label: projectTemplateLabels[value] }));

  const leadOptions = [
    { value: "none", label: "Sin responsable (yo)" },
    ...(members ?? []).map((member) => ({
      value: member.userId,
      label: member.fullName ?? member.email,
    })),
    ...(project?.leadUserId &&
    !(members ?? []).some((member) => member.userId === project.leadUserId)
      ? [
          {
            value: project.leadUserId,
            label: project.leadName ?? "Responsable actual",
          },
        ]
      : []),
  ];

  async function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
    e.preventDefault();
    if (submitting) return;

    setSubmitting(true);

    const payload: CreateProjectRequest = {
      name: name,
      description: description,
      color: color,
      teamId: teamId === "" ? null : teamId,
      ...(isEditing
        ? {}
        : {
            key: key.trim() || null,
            template,
            leadUserId: teamId && leadUserId ? leadUserId : null,
          }),
    };

    try {
      const result = await saveProjectAction(project?.id ?? null, payload);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: isEditing ? "Proyecto editado" : "Proyecto creado",
        description: result.data.name,
        type: "success",
      });
      onSaved?.(result.data);
      onOpenChange(false);
    } catch {
      setError("No se pudo guardar el proyecto.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[calc(100dvh-2rem)] overflow-y-auto sm:max-w-md">
        <form onSubmit={handleSubmit} className="contents">
          <DialogHeader>
            <DialogTitle>{isEditing ? "Editar proyecto" : "Nuevo proyecto"}</DialogTitle>
            <DialogDescription>
              {isEditing
                ? "Actualiza los datos del proyecto."
                : "Completa los datos para crear un nuevo proyecto."}
            </DialogDescription>
          </DialogHeader>

          {error && (
            <p role="alert" className="text-sm text-destructive">
              {error}
            </p>
          )}
          {expired && <SessionExpired />}
          <FieldGroup>
            <Field>
              <FieldLabel htmlFor="name">
                Nombre <span className="text-destructive">*</span>
              </FieldLabel>
              <Input
                id="name"
                name="name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                required
                disabled={submitting}
              />
            </Field>

            <Field>
              <FieldLabel htmlFor="description">Descripción</FieldLabel>
              <Textarea
                id="description"
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                className="resize-none"
                disabled={submitting}
              />
            </Field>

            {!isEditing ? (
              <>
                <Field>
                  <FieldLabel htmlFor="key">Clave del proyecto</FieldLabel>
                  <Input
                    id="key"
                    value={key}
                    onChange={(e) =>
                      setKey(e.target.value.toUpperCase().replace(/[^A-Z0-9]/g, ""))
                    }
                    placeholder="Se genera a partir del nombre"
                    maxLength={10}
                    disabled={submitting}
                  />
                  <p className="text-xs text-muted-foreground">
                    Entre 2 y 10 caracteres. Empieza con una letra y usa solo letras y números.
                  </p>
                </Field>

                <Field>
                  <FieldLabel htmlFor="template">Plantilla</FieldLabel>
                  <Select
                    items={templateOptions}
                    value={String(template)}
                    onValueChange={(value) => setTemplate(Number(value) as ProjectTemplate)}
                    disabled={submitting}
                  >
                    <SelectTrigger id="template" className="w-full">
                      <SelectValue placeholder="Selecciona una plantilla" />
                    </SelectTrigger>
                    <SelectContent alignItemWithTrigger>
                      <SelectGroup>
                        {templateOptions.map((item) => (
                          <SelectItem key={item.value} value={item.value}>
                            {item.label}
                          </SelectItem>
                        ))}
                      </SelectGroup>
                    </SelectContent>
                  </Select>
                  <p className="text-xs text-muted-foreground">
                    {projectTemplateDescriptions[template]}
                  </p>
                </Field>

                {teamId && (
                  <Field>
                    <FieldLabel htmlFor="lead">Responsable</FieldLabel>
                    <Select
                      items={leadOptions}
                      value={leadUserId || "none"}
                      onValueChange={(value) =>
                        setLeadUserId(value === "none" ? "" : (value ?? ""))
                      }
                      disabled={submitting || !members}
                    >
                      <SelectTrigger id="lead" className="w-full">
                        <SelectValue placeholder="Selecciona un responsable" />
                      </SelectTrigger>
                      <SelectContent alignItemWithTrigger>
                        <SelectGroup>
                          {leadOptions.map((item) => (
                            <SelectItem key={item.value} value={item.value}>
                              {item.label}
                            </SelectItem>
                          ))}
                        </SelectGroup>
                      </SelectContent>
                    </Select>
                  </Field>
                )}
              </>
            ) : (
              <div className="flex flex-wrap items-center gap-2 text-sm">
                <Badge variant="outline">{project?.key}</Badge>
                <span className="text-muted-foreground">
                  {project ? projectTemplateLabels[project.template] : ""}
                </span>
                <span className="text-muted-foreground">
                  · La clave y la plantilla no se pueden cambiar.
                </span>
              </div>
            )}

            <Field>
              <FieldLabel htmlFor="project-team">Espacio de trabajo</FieldLabel>
              <Select
                items={teamOptions}
                value={teamId || "none"}
                onValueChange={(value) => setTeamId(value === "none" ? "" : (value ?? ""))}
                disabled={submitting || isEditing || !teams}
              >
                <SelectTrigger id="project-team" className="w-full">
                  <SelectValue placeholder="Selecciona un espacio" />
                </SelectTrigger>
                <SelectContent alignItemWithTrigger>
                  <SelectGroup>
                    {teamOptions.map((item) => (
                      <SelectItem key={item.value} value={item.value}>
                        {item.label}
                      </SelectItem>
                    ))}
                  </SelectGroup>
                </SelectContent>
              </Select>
              <p className="text-xs text-muted-foreground">
                {isEditing
                  ? "El espacio de trabajo no se puede cambiar una vez creado el proyecto."
                  : "Los proyectos de equipo son visibles para todos sus integrantes."}
              </p>
            </Field>

            <Field>
              <FieldLabel htmlFor="color">Color</FieldLabel>
              <ColorPicker
                id="accent-color"
                value={color}
                onValueChange={(e) => setColor(e || "")}
              />
            </Field>
          </FieldGroup>

          <DialogFooter>
            <DialogClose
              render={
                <Button type="button" variant="outline" disabled={submitting}>
                  Cancelar
                </Button>
              }
            />
            <Button type="submit" disabled={submitting}>
              {submitting ? (
                <>
                  <Spinner />
                  Guardando
                </>
              ) : (
                <>Guardar</>
              )}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

export function DeleteDialog({
  project,
  onOpenChange,
  onConfirm,
  deleting,
  error,
  expired,
}: {
  project: ProjectResponse | null;
  onOpenChange: (open: boolean) => void;
  onConfirm: () => void;
  deleting: boolean;
  error?: string | null;
  expired?: boolean;
}) {
  return (
    <AlertDialog open={Boolean(project)} onOpenChange={onOpenChange}>
      <AlertDialogContent size="sm">
        <AlertDialogHeader>
          <AlertDialogTitle>¿Eliminar proyecto?</AlertDialogTitle>
          <AlertDialogDescription>
            El proyecto {project?.name} se eliminará de manera permanente. No habrá vuelta atrás.
          </AlertDialogDescription>
        </AlertDialogHeader>
        {error && (
          <p role="alert" className="text-sm text-destructive">
            {error}
          </p>
        )}
        {expired && <SessionExpired />}
        <AlertDialogFooter>
          <AlertDialogCancel variant="outline" disabled={deleting}>
            Cancelar
          </AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            onClick={(e) => {
              e.preventDefault();
              onConfirm();
            }}
            disabled={deleting}
          >
            {deleting ? (
              <>
                <Spinner />
                Eliminando
              </>
            ) : (
              <>Eliminar</>
            )}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
