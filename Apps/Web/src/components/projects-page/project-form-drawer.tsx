"use client";

import { useState, type SubmitEvent } from "react";
import { saveProject } from "@/actions/projects-actions";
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
import { Field, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Textarea } from "@/components/ui/textarea";
import { toast } from "@/components/ui/toast";
import { useKeySuggestion } from "@/hooks/use-key-suggestion";
import { useIsMobile } from "@/hooks/use-mobile";
import { useOpenKey } from "@/hooks/use-open-key";
import { useRefreshHold } from "@/hooks/use-realtime";
import {
  PROJECT_DESCRIPTION_MAX_LENGTH,
  PROJECT_KEY_PATTERN,
  PROJECT_NAME_MAX_LENGTH,
  type ProjectResponse,
} from "@/lib/api/projects";
import type { TeamResponse } from "@/lib/api/teams";
import { DEFAULT_PROJECT_COLOR } from "@/lib/util/constants";
import ProjectColorField from "./project-color-field";
import ProjectKeyField from "./project-key-field";
import ProjectTeamField from "./project-team-field";

/** Drawer para crear (`project` null) o editar un proyecto. */
export default function ProjectFormDrawer({
  open,
  onOpenChange,
  project,
  defaultTeam,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  project: ProjectResponse | null;
  /** Equipo predeterminado de un proyecto nuevo; sin él, se crea como personal. */
  defaultTeam?: Pick<TeamResponse, "id" | "name"> | null;
  onSaved: () => void;
}) {
  const isMobile = useIsMobile();
  const formKey = useOpenKey(open);
  useRefreshHold(open);
  const [saving, setSaving] = useState(false);

  return (
    <Drawer
      open={open}
      onOpenChange={(next) => {
        if (!saving) onOpenChange(next);
      }}
      swipeDirection={isMobile ? "down" : "right"}
    >
      <DrawerContent>
        <DrawerHeader>
          <DrawerTitle>{project ? "Editar proyecto" : "Nuevo proyecto"}</DrawerTitle>
          <DrawerDescription>
            {project
              ? "Actualiza los datos del proyecto."
              : "Completa los datos para crear un nuevo proyecto."}
          </DrawerDescription>
        </DrawerHeader>
        <ProjectForm
          key={formKey}
          project={project}
          defaultTeam={defaultTeam ?? null}
          saving={saving}
          onSavingChange={setSaving}
          onSaved={() => {
            onOpenChange(false);
            onSaved();
          }}
        />
      </DrawerContent>
    </Drawer>
  );
}

function ProjectForm({
  project,
  defaultTeam,
  saving,
  onSavingChange,
  onSaved,
}: {
  project: ProjectResponse | null;
  defaultTeam: Pick<TeamResponse, "id" | "name"> | null;
  saving: boolean;
  onSavingChange: (saving: boolean) => void;
  onSaved: () => void;
}) {
  const [name, setName] = useState(project?.name ?? "");
  const [description, setDescription] = useState(project?.description ?? "");
  const [color, setColor] = useState(project?.color ?? DEFAULT_PROJECT_COLOR);
  const [teamId, setTeamId] = useState<string | null>(
    project ? project.teamId : (defaultTeam?.id ?? null),
  );
  // Es null mientras se use la sugerida, que cambia con el nombre y el equipo.
  const [chosenKey, setChosenKey] = useState<string | null>(project?.key ?? null);
  const suggestedKey = useKeySuggestion(name, teamId, chosenKey === null);
  const [nameError, setNameError] = useState<string | null>(null);
  const [keyError, setKeyError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    if (!name.trim()) {
      setNameError("El nombre es obligatorio.");
      document.getElementById("project-name")?.focus();
      return;
    }

    if (chosenKey !== null && !PROJECT_KEY_PATTERN.test(chosenKey)) {
      setKeyError("Usa de 2 a 10 letras de la A a la Z o números, y empieza con letra.");
      document.getElementById("project-key")?.focus();
      return;
    }

    onSavingChange(true);
    setError(null);
    try {
      const result = await saveProject(project?.id ?? null, {
        name,
        // Solo se envía si la persona la eligió, para no deshacer el cambio de alguien más.
        key: chosenKey === null || chosenKey === project?.key ? undefined : chosenKey,
        description,
        color,
        teamId,
      });
      if (!result.ok) {
        setError(result.error);
        return;
      }
      toast.add({
        title: project ? "Proyecto actualizado" : "Proyecto creado",
        // Un proyecto creado en otro espacio no aparece en la lista actual.
        description: result.data.teamName
          ? `${result.data.name} · ${result.data.teamName}`
          : result.data.name,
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
    <form
      onSubmit={(event) => void handleSubmit(event)}
      noValidate
      className="flex min-h-0 flex-1 flex-col"
    >
      <div className="min-h-0 flex-1 overflow-y-auto px-4 py-1">
        <FieldGroup>
          {error && (
            <Alert variant="destructive" role="alert">
              <AlertTitle>No se pudo guardar el proyecto</AlertTitle>
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          )}

          <Field data-invalid={nameError ? true : undefined}>
            <FieldLabel htmlFor="project-name">
              Nombre <span className="text-destructive">*</span>
            </FieldLabel>
            <Input
              id="project-name"
              value={name}
              onChange={(event) => {
                setName(event.target.value);
                setNameError(null);
              }}
              maxLength={PROJECT_NAME_MAX_LENGTH}
              required
              aria-invalid={nameError ? true : undefined}
              aria-describedby={nameError ? "project-name-error" : undefined}
              disabled={saving}
            />
            {nameError && <FieldError id="project-name-error">{nameError}</FieldError>}
          </Field>

          <ProjectKeyField
            value={chosenKey ?? suggestedKey}
            currentKey={project?.key ?? null}
            error={keyError}
            onChange={(key) => {
              setChosenKey(key);
              setKeyError(null);
            }}
            onBlur={() => {
              // Un proyecto nuevo sin clave vuelve a usar la sugerida.
              if (!project && chosenKey === "") setChosenKey(null);
            }}
            disabled={saving}
          />

          <Field>
            <FieldLabel htmlFor="project-description">Descripción</FieldLabel>
            <Textarea
              id="project-description"
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              maxLength={PROJECT_DESCRIPTION_MAX_LENGTH}
              className="min-h-24"
              disabled={saving}
            />
          </Field>

          <ProjectColorField value={color} onChange={setColor} disabled={saving} />

          <ProjectTeamField
            project={project}
            defaultTeam={defaultTeam}
            value={teamId}
            onChange={setTeamId}
            disabled={saving}
          />
        </FieldGroup>
      </div>

      <DrawerFooter className="flex-row justify-end">
        <DrawerClose render={<Button type="button" variant="outline" disabled={saving} />}>
          Cancelar
        </DrawerClose>
        <Button type="submit" disabled={saving}>
          {saving && <Spinner />}
          {saving ? "Guardando..." : project ? "Guardar cambios" : "Crear proyecto"}
        </Button>
      </DrawerFooter>
    </form>
  );
}
