"use client";

import { useState, useTransition, type SubmitEvent } from "react";
import { updateNotificationPreferences } from "@/actions/account-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Field,
  FieldContent,
  FieldDescription,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Separator } from "@/components/ui/separator";
import { Spinner } from "@/components/ui/spinner";
import { Switch } from "@/components/ui/switch";
import { toast } from "@/components/ui/toast";
import type { NotificationPreferences } from "@/lib/api/notifications";

type PreferenceKey = keyof NotificationPreferences;

const EMAIL_TYPES: { key: PreferenceKey; label: string; description: string }[] = [
  {
    key: "emailForAssignments",
    label: "Asignaciones",
    description: "Cuando alguien te asigna una tarea.",
  },
  {
    key: "emailForComments",
    label: "Comentarios",
    description: "Cuando alguien comenta una tarea que sigues.",
  },
  {
    key: "emailForMentions",
    label: "Menciones",
    description: "Cuando alguien te menciona en una tarea o en un comentario.",
  },
  {
    key: "emailForDueDates",
    label: "Fechas límite",
    description: "Dos días antes de que venza una tarea tuya, y cuando ya venció.",
  },
  {
    key: "emailForInvitations",
    label: "Invitaciones",
    description: "Cuando te invitan a un equipo.",
  },
  {
    key: "emailForTeamActivity",
    label: "Actividad del equipo",
    description: "Cuando hay novedades en tus equipos.",
  },
];

export default function PreferencesForm({ preferences }: { preferences: NotificationPreferences }) {
  const [saving, startSaving] = useTransition();
  const [saved, setSaved] = useState(preferences);
  const [values, setValues] = useState(preferences);
  const [error, setError] = useState<string | null>(null);

  const changed = (["emailEnabled", ...EMAIL_TYPES.map(({ key }) => key)] as const).some(
    (key) => values[key] !== saved[key],
  );

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    setError(null);
    startSaving(async () => {
      try {
        const result = await updateNotificationPreferences(values);
        if (!result.ok) {
          setError(result.error);
          return;
        }
        setSaved(result.data);
        setValues(result.data);
        toast.add({ title: "Preferencias actualizadas", type: "success" });
      } catch {
        setError("No se pudo conectar con el servidor.");
      }
    });
  }

  function renderSwitch(key: PreferenceKey, label: string, description: string, disabled: boolean) {
    const id = `preference-${key}`;
    return (
      <Field key={key} orientation="horizontal" data-disabled={disabled || undefined}>
        <FieldContent>
          <FieldLabel htmlFor={id}>{label}</FieldLabel>
          <FieldDescription id={`${id}-description`}>{description}</FieldDescription>
        </FieldContent>
        <Switch
          id={id}
          checked={values[key]}
          onCheckedChange={(checked) => setValues((current) => ({ ...current, [key]: checked }))}
          aria-describedby={`${id}-description`}
          disabled={disabled}
        />
      </Field>
    );
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>
          <h2>Notificaciones por correo</h2>
        </CardTitle>
        <CardDescription>
          Elige qué recibes por correo. En TaskFlow siempre verás todas tus notificaciones.
        </CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit}>
          <FieldGroup>
            {error && (
              <Alert variant="destructive">
                <AlertTitle>No se pudieron guardar las preferencias</AlertTitle>
                <AlertDescription>{error}</AlertDescription>
              </Alert>
            )}
            {renderSwitch(
              "emailEnabled",
              "Recibir correos",
              "Al apagarlo no recibirás ningún correo y se conservará lo que elegiste abajo.",
              saving,
            )}
            <Separator />
            {EMAIL_TYPES.map(({ key, label, description }) =>
              renderSwitch(key, label, description, saving || !values.emailEnabled),
            )}
            <Button type="submit" className="self-end" disabled={saving || !changed}>
              {saving && <Spinner />}
              {saving ? "Guardando..." : "Guardar cambios"}
            </Button>
          </FieldGroup>
        </form>
      </CardContent>
    </Card>
  );
}
