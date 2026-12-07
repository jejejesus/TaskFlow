"use client";

import { useState, useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { ArrowLeft01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldContent,
  FieldDescription,
  FieldLegend,
  FieldSet,
  FieldTitle,
} from "@/components/ui/field";
import { Spinner } from "@/components/ui/spinner";
import { Switch } from "@/components/ui/switch";
import { toast } from "@/components/ui/toast";
import { updateNotificationPreferencesAction } from "@/actions/notification-actions";
import type {
  NotificationPreferenceResponse,
  UpdateNotificationPreferencesRequest,
} from "@/lib/api/notifications";

function ToggleRow({
  id,
  label,
  description,
  checked,
  disabled,
  onChange,
}: {
  id: string;
  label: string;
  description: string;
  checked: boolean;
  disabled?: boolean;
  onChange: (checked: boolean) => void;
}) {
  return (
    <Field orientation="horizontal" className="rounded-xl border p-4">
      <FieldContent>
        <FieldTitle>{label}</FieldTitle>
        <FieldDescription>{description}</FieldDescription>
      </FieldContent>
      <Switch
        id={id}
        checked={checked}
        disabled={disabled}
        onCheckedChange={onChange}
        aria-label={label}
      />
    </Field>
  );
}

export function NotificationPreferencesForm({
  preferences,
}: {
  preferences: NotificationPreferenceResponse;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const [emailEnabled, setEmailEnabled] = useState(preferences.emailEnabled);
  const [emailForMentions, setEmailForMentions] = useState(preferences.emailForMentions);
  const [emailForInvitations, setEmailForInvitations] = useState(
    preferences.emailForInvitations,
  );
  const [emailForTeamActivity, setEmailForTeamActivity] = useState(
    preferences.emailForTeamActivity,
  );

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const input: UpdateNotificationPreferencesRequest = {
      emailEnabled,
      emailForMentions,
      emailForInvitations,
      emailForTeamActivity,
    };

    startTransition(async () => {
      const result = await updateNotificationPreferencesAction(input);
      if (!result.success) {
        toast.add({
          title: "No se pudieron guardar las preferencias",
          description: result.error,
          type: "error",
        });
        return;
      }
      toast.add({ title: "Preferencias actualizadas", type: "success" });
      router.refresh();
    });
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full max-w-2xl flex-col gap-4">
      <div>
        <Button variant="ghost" size="sm" render={<Link href="/notifications" />}>
          <HugeiconsIcon icon={ArrowLeft01Icon} />
          Volver a notificaciones
        </Button>
      </div>

      <ToggleRow
        id="email-enabled"
        label="Notificaciones por correo"
        description="Activa o desactiva todos los correos de TaskFlow."
        checked={emailEnabled}
        disabled={pending}
        onChange={setEmailEnabled}
      />

      <FieldSet className="gap-2" disabled={pending || !emailEnabled}>
        <FieldLegend variant="label">Enviar correo cuando...</FieldLegend>
        <ToggleRow
          id="email-mentions"
          label="Me mencionen"
          description="Alguien te mencione con @ en una tarea de un equipo."
          checked={emailForMentions}
          disabled={pending || !emailEnabled}
          onChange={setEmailForMentions}
        />
        <ToggleRow
          id="email-invitations"
          label="Me inviten a un equipo"
          description="Recibe la invitación y su seguimiento por correo."
          checked={emailForInvitations}
          disabled={pending || !emailEnabled}
          onChange={setEmailForInvitations}
        />
        <ToggleRow
          id="email-team-activity"
          label="Haya actividad en mis equipos"
          description="Cambios relevantes en integrantes, proyectos y tareas."
          checked={emailForTeamActivity}
          disabled={pending || !emailEnabled}
          onChange={setEmailForTeamActivity}
        />
      </FieldSet>

      <div>
        <Button type="submit" disabled={pending}>
          {pending ? <Spinner /> : null}
          Guardar preferencias
        </Button>
      </div>
    </form>
  );
}
