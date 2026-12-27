"use client";

import { useState, type SubmitEvent } from "react";
import { saveTeam } from "@/actions/teams-actions";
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
import { useIsMobile } from "@/hooks/use-mobile";
import { useOpenKey } from "@/hooks/use-open-key";
import { useRefreshHold } from "@/hooks/use-realtime";
import {
  TEAM_DESCRIPTION_MAX_LENGTH,
  TEAM_NAME_MAX_LENGTH,
  type TeamResponse,
} from "@/lib/api/teams";

/** Drawer para crear (`team` null) o editar un equipo. */
export default function TeamFormDrawer({
  open,
  onOpenChange,
  team,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  team: TeamResponse | null;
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
          <DrawerTitle>{team ? "Editar equipo" : "Nuevo equipo"}</DrawerTitle>
          <DrawerDescription>
            {team
              ? "Actualiza los datos del equipo."
              : "Completa los datos para crear un nuevo equipo."}
          </DrawerDescription>
        </DrawerHeader>
        <TeamForm
          key={formKey}
          team={team}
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

function TeamForm({
  team,
  saving,
  onSavingChange,
  onSaved,
}: {
  team: TeamResponse | null;
  saving: boolean;
  onSavingChange: (saving: boolean) => void;
  onSaved: () => void;
}) {
  const [name, setName] = useState(team?.name ?? "");
  const [description, setDescription] = useState(team?.description ?? "");
  const [nameError, setNameError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    if (!name.trim()) {
      setNameError("El nombre es obligatorio.");
      document.getElementById("team-name")?.focus();
      return;
    }

    onSavingChange(true);
    setError(null);
    try {
      const result = await saveTeam(team?.id ?? null, { name, description });
      if (!result.ok) {
        setError(result.error);
        return;
      }
      toast.add({
        title: team ? "Equipo actualizado" : "Equipo creado",
        description: result.data.name,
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
              <AlertTitle>No se pudo guardar el equipo</AlertTitle>
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          )}

          <Field data-invalid={nameError ? true : undefined}>
            <FieldLabel htmlFor="team-name">
              Nombre <span className="text-destructive">*</span>
            </FieldLabel>
            <Input
              id="team-name"
              value={name}
              onChange={(event) => {
                setName(event.target.value);
                setNameError(null);
              }}
              maxLength={TEAM_NAME_MAX_LENGTH}
              required
              aria-invalid={nameError ? true : undefined}
              aria-describedby={nameError ? "team-name-error" : undefined}
              disabled={saving}
            />
            {nameError && <FieldError id="team-name-error">{nameError}</FieldError>}
          </Field>

          <Field>
            <FieldLabel htmlFor="team-description">Descripción</FieldLabel>
            <Textarea
              id="team-description"
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              maxLength={TEAM_DESCRIPTION_MAX_LENGTH}
              className="min-h-24"
              disabled={saving}
            />
          </Field>
        </FieldGroup>
      </div>

      <DrawerFooter className="flex-row justify-end">
        <DrawerClose render={<Button type="button" variant="outline" disabled={saving} />}>
          Cancelar
        </DrawerClose>
        <Button type="submit" disabled={saving}>
          {saving && <Spinner />}
          {saving ? "Guardando..." : team ? "Guardar cambios" : "Crear equipo"}
        </Button>
      </DrawerFooter>
    </form>
  );
}
