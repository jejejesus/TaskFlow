"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  Archive02Icon,
  ArrowLeft01Icon,
  CancelCircleIcon,
  CheckmarkCircle02Icon,
  Edit03Icon,
  Settings02Icon,
  UserGroupIcon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import ProjectFormDialog from "@/components/projects-page/project-form";
import { SessionExpired } from "@/components/session-expired";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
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
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field";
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
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { toast } from "@/components/ui/toast";
import {
  assignProjectLeadAction,
  changeProjectStatusAction,
  updateProjectSettingsAction,
} from "@/actions/project-actions";
import {
  ProjectStatus,
  projectStatusLabels,
  projectTemplateLabels,
  type ProjectComponentResponse,
  type ProjectResponse,
  type ProjectSettingsResponse,
  type ProjectVersionResponse,
} from "@/lib/api/projects";
import type { TeamMemberResponse } from "@/lib/api/teams";
import { ComponentsSection } from "./components-section";
import { VersionsSection } from "./versions-section";

const statusVariant = {
  [ProjectStatus.Active]: "default",
  [ProjectStatus.Archived]: "secondary",
  [ProjectStatus.Closed]: "outline",
  [ProjectStatus.Deleted]: "destructive",
} as const;

export function ProjectSettings({
  project,
  settings,
  components,
  versions,
  members,
}: {
  project: ProjectResponse;
  settings: ProjectSettingsResponse;
  components: ProjectComponentResponse[];
  versions: ProjectVersionResponse[];
  members: TeamMemberResponse[];
}) {
  const router = useRouter();
  const [editOpen, setEditOpen] = useState(false);

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="ghost" size="sm" render={<Link href={`/projects/${project.id}`} />}>
          <HugeiconsIcon icon={ArrowLeft01Icon} />
          Volver al proyecto
        </Button>
        <Button variant="secondary" onClick={() => setEditOpen(true)}>
          <HugeiconsIcon icon={Edit03Icon} />
          Editar proyecto
        </Button>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex flex-wrap items-center gap-2 text-xl">
            <HugeiconsIcon icon={Settings02Icon} size={22} />
            {project.name}
            <Badge variant="secondary">{project.key}</Badge>
            <Badge variant={statusVariant[project.status]}>
              {projectStatusLabels[project.status]}
            </Badge>
          </CardTitle>
          <CardDescription>
            {project.description ?? "Sin descripción."}
          </CardDescription>
          <div className="flex flex-wrap gap-4 pt-2 text-sm text-muted-foreground">
            <span>Plantilla: {projectTemplateLabels[project.template]}</span>
            <span>Responsable: {project.leadName ?? "Sin asignar"}</span>
            {project.teamName && <span>Equipo: {project.teamName}</span>}
          </div>
        </CardHeader>
      </Card>

      <ProjectFormDialog
        open={editOpen}
        onOpenChange={setEditOpen}
        project={project}
        onSaved={() => router.refresh()}
      />

      <Tabs defaultValue="general" className="gap-4">
        <TabsList>
          <TabsTrigger value="general">General</TabsTrigger>
          <TabsTrigger value="components">Componentes</TabsTrigger>
          <TabsTrigger value="versions">Versiones</TabsTrigger>
        </TabsList>

        <TabsContent value="general" className="flex flex-col gap-4">
          <FeaturesCard projectId={project.id} settings={settings} onChanged={() => router.refresh()} />
          <LeadCard project={project} members={members} onChanged={() => router.refresh()} />
          <LifecycleCard project={project} onChanged={() => router.refresh()} />
        </TabsContent>

        <TabsContent value="components">
          <ComponentsSection
            projectId={project.id}
            components={components}
            members={members}
            onChanged={() => router.refresh()}
          />
        </TabsContent>

        <TabsContent value="versions">
          <VersionsSection
            projectId={project.id}
            versions={versions}
            onChanged={() => router.refresh()}
          />
        </TabsContent>
      </Tabs>
    </div>
  );
}

function FeaturesCard({
  projectId,
  settings,
  onChanged,
}: {
  projectId: string;
  settings: ProjectSettingsResponse;
  onChanged: () => void;
}) {
  const [values, setValues] = useState(settings);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  function toggle(field: keyof ProjectSettingsResponse, value: boolean) {
    setValues((current) => ({ ...current, [field]: value }));
  }

  async function save() {
    if (submitting) return;
    setSubmitting(true);
    setError(null);
    try {
      const result = await updateProjectSettingsAction(projectId, values);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      setValues(result.data);
      toast.add({ title: "Configuración actualizada", type: "success" });
      onChanged();
    } catch {
      setError("No se pudo guardar la configuración.");
    } finally {
      setSubmitting(false);
    }
  }

  const options: {
    field: keyof ProjectSettingsResponse;
    label: string;
    description: string;
  }[] = [
    {
      field: "enableBoard",
      label: "Tablero Kanban",
      description: "Muestra el tablero de tareas con columnas por estado.",
    },
    {
      field: "enableSprints",
      label: "Sprints",
      description: "Habilita la planificación por iteraciones.",
    },
    {
      field: "enableComponents",
      label: "Componentes",
      description: "Permite organizar el trabajo en componentes.",
    },
    {
      field: "enableVersions",
      label: "Versiones y releases",
      description: "Permite planificar y publicar versiones del proyecto.",
    },
  ];

  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-base">Funciones del proyecto</CardTitle>
        <CardDescription>
          Activa o desactiva las funciones disponibles según la plantilla.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        {error && (
          <p role="alert" className="text-sm text-destructive">
            {error}
          </p>
        )}
        {expired && <SessionExpired />}
        <FieldGroup>
          {options.map((option) => (
            <Field key={option.field} orientation="horizontal">
              <div className="flex flex-1 flex-col">
                <FieldLabel htmlFor={`feature-${option.field}`}>{option.label}</FieldLabel>
                <FieldDescription>{option.description}</FieldDescription>
              </div>
              <Switch
                id={`feature-${option.field}`}
                checked={values[option.field]}
                onCheckedChange={(checked) => toggle(option.field, checked)}
                disabled={submitting}
              />
            </Field>
          ))}
        </FieldGroup>
        <div>
          <Button onClick={save} disabled={submitting}>
            {submitting ? (
              <>
                <Spinner />
                Guardando
              </>
            ) : (
              "Guardar configuración"
            )}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}

function LeadCard({
  project,
  members,
  onChanged,
}: {
  project: ProjectResponse;
  members: TeamMemberResponse[];
  onChanged: () => void;
}) {
  const [leadUserId, setLeadUserId] = useState(project.leadUserId ?? "");
  const [busy, setBusy] = useState(false);

  const options = [
    ...(members ?? []).map((member) => ({
      value: member.userId,
      label: member.fullName ?? member.email,
    })),
    ...(project.leadUserId && !members.some((member) => member.userId === project.leadUserId)
      ? [{ value: project.leadUserId, label: project.leadName ?? "Responsable actual" }]
      : []),
  ];

  async function change(value: string | null) {
    if (!value || value === leadUserId || busy) return;
    setBusy(true);
    try {
      const result = await assignProjectLeadAction(project.id, value);
      if (!result.success) {
        toast.add({ title: "No se pudo asignar el responsable", description: result.error });
        return;
      }
      setLeadUserId(value);
      toast.add({
        title: "Responsable actualizado",
        description: result.data.leadName ?? undefined,
        type: "success",
      });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo asignar el responsable" });
    } finally {
      setBusy(false);
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="flex items-center gap-2 text-base">
          <HugeiconsIcon icon={UserGroupIcon} />
          Responsable del proyecto
        </CardTitle>
        <CardDescription>
          El responsable debe pertenecer al equipo del proyecto.
        </CardDescription>
      </CardHeader>
      <CardContent>
        {project.teamId ? (
          <Field>
            <FieldLabel htmlFor="project-lead">Persona responsable</FieldLabel>
            <Select
              items={options}
              value={leadUserId}
              onValueChange={change}
              disabled={busy || options.length === 0}
            >
              <SelectTrigger id="project-lead" className="w-full sm:w-80">
                <SelectValue placeholder="Selecciona un responsable" />
              </SelectTrigger>
              <SelectContent alignItemWithTrigger>
                <SelectGroup>
                  {options.map((option) => (
                    <SelectItem key={option.value} value={option.value}>
                      {option.label}
                    </SelectItem>
                  ))}
                </SelectGroup>
              </SelectContent>
            </Select>
          </Field>
        ) : (
          <p className="text-sm text-muted-foreground">
            En los proyectos personales el responsable es siempre su propietario.
          </p>
        )}
      </CardContent>
    </Card>
  );
}

function LifecycleCard({
  project,
  onChanged,
}: {
  project: ProjectResponse;
  onChanged: () => void;
}) {
  const [target, setTarget] = useState<ProjectStatus | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  const labels: Partial<Record<ProjectStatus, string>> = {
    [ProjectStatus.Active]: "reactivar",
    [ProjectStatus.Archived]: "archivar",
    [ProjectStatus.Closed]: "cerrar",
  };

  async function confirm() {
    if (!target || busy) return;
    setBusy(true);
    setError(null);
    try {
      const result = await changeProjectStatusAction(project.id, target);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: "Estado del proyecto actualizado",
        description: projectStatusLabels[target],
        type: "success",
      });
      setTarget(null);
      onChanged();
    } catch {
      setError("No se pudo cambiar el estado del proyecto.");
    } finally {
      setBusy(false);
    }
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle className="flex items-center gap-2 text-base">
          <HugeiconsIcon icon={Archive02Icon} />
          Estado del proyecto
        </CardTitle>
        <CardDescription>
          Archiva o cierra el proyecto cuando ya no esté activo. Puedes reactivarlo después.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-wrap items-center gap-2">
        <Badge variant={statusVariant[project.status]}>
          {projectStatusLabels[project.status]}
        </Badge>
        {project.status !== ProjectStatus.Active && (
          <Button variant="secondary" onClick={() => setTarget(ProjectStatus.Active)}>
            <HugeiconsIcon icon={CheckmarkCircle02Icon} />
            Reactivar
          </Button>
        )}
        {project.status !== ProjectStatus.Archived && (
          <Button variant="outline" onClick={() => setTarget(ProjectStatus.Archived)}>
            <HugeiconsIcon icon={Archive02Icon} />
            Archivar
          </Button>
        )}
        {project.status !== ProjectStatus.Closed && (
          <Button variant="outline" onClick={() => setTarget(ProjectStatus.Closed)}>
            <HugeiconsIcon icon={CancelCircleIcon} />
            Cerrar
          </Button>
        )}
      </CardContent>

      <AlertDialog open={target !== null} onOpenChange={(open) => !open && setTarget(null)}>
        <AlertDialogContent size="sm">
          <AlertDialogHeader>
            <AlertDialogTitle>
              ¿{target ? labels[target] : ""} el proyecto?
            </AlertDialogTitle>
            <AlertDialogDescription>
              El proyecto {project.name} pasará al estado {target ? projectStatusLabels[target] : ""}.
              Podrás cambiar el estado más adelante.
            </AlertDialogDescription>
          </AlertDialogHeader>
          {error && (
            <p role="alert" className="text-sm text-destructive">
              {error}
            </p>
          )}
          {expired && <SessionExpired />}
          <AlertDialogFooter>
            <AlertDialogCancel variant="outline" disabled={busy}>
              Cancelar
            </AlertDialogCancel>
            <AlertDialogAction
              onClick={(event) => {
                event.preventDefault();
                confirm();
              }}
              disabled={busy}
            >
              {busy ? (
                <>
                  <Spinner />
                  Guardando
                </>
              ) : (
                "Confirmar"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </Card>
  );
}
