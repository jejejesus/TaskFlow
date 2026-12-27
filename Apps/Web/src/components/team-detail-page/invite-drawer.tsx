"use client";

import { useState, type SubmitEvent } from "react";
import { inviteToTeam } from "@/actions/teams-actions";
import TeamRoleSelect from "@/components/teams-page/team-role-select";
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
import { Field, FieldDescription, FieldError, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { useIsMobile } from "@/hooks/use-mobile";
import { useOpenKey } from "@/hooks/use-open-key";
import { useRefreshHold } from "@/hooks/use-realtime";
import { TeamRole } from "@/lib/api/teams";
import { teamRoleDescriptions } from "@/lib/util/constants";

export default function InviteDrawer({
  open,
  onOpenChange,
  teamId,
  onInvited,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  teamId: string;
  onInvited: () => void;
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
          <DrawerTitle>Invitar al equipo</DrawerTitle>
          <DrawerDescription>
            La persona verá la invitación en Equipos al entrar con ese correo. Vence en 7 días.
          </DrawerDescription>
        </DrawerHeader>
        <InviteForm
          key={formKey}
          teamId={teamId}
          saving={saving}
          onSavingChange={setSaving}
          onInvited={() => {
            onOpenChange(false);
            onInvited();
          }}
        />
      </DrawerContent>
    </Drawer>
  );
}

function InviteForm({
  teamId,
  saving,
  onSavingChange,
  onInvited,
}: {
  teamId: string;
  saving: boolean;
  onSavingChange: (saving: boolean) => void;
  onInvited: () => void;
}) {
  const [email, setEmail] = useState("");
  const [role, setRole] = useState(TeamRole.Member);
  const [emailError, setEmailError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    const input = document.getElementById("invite-email") as HTMLInputElement | null;
    if (!email.trim() || input?.validity.typeMismatch) {
      setEmailError(email.trim() ? "Escribe un correo válido." : "El correo es obligatorio.");
      input?.focus();
      return;
    }

    onSavingChange(true);
    setError(null);
    try {
      const result = await inviteToTeam(teamId, { email, role });
      if (!result.ok) {
        setError(result.error);
        return;
      }
      toast.add({ title: "Invitación creada", description: result.data.email, type: "success" });
      onInvited();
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
              <AlertTitle>No se pudo crear la invitación</AlertTitle>
              <AlertDescription>{error}</AlertDescription>
            </Alert>
          )}

          <Field data-invalid={emailError ? true : undefined}>
            <FieldLabel htmlFor="invite-email">
              Correo <span className="text-destructive">*</span>
            </FieldLabel>
            <Input
              id="invite-email"
              type="email"
              autoComplete="off"
              value={email}
              onChange={(event) => {
                setEmail(event.target.value);
                setEmailError(null);
              }}
              required
              aria-invalid={emailError ? true : undefined}
              aria-describedby={emailError ? "invite-email-error" : undefined}
              disabled={saving}
            />
            {emailError && <FieldError id="invite-email-error">{emailError}</FieldError>}
          </Field>

          <Field>
            <FieldLabel htmlFor="invite-role">Rol</FieldLabel>
            <TeamRoleSelect
              id="invite-role"
              className="w-full"
              value={role}
              onChange={setRole}
              disabled={saving}
            />
            <FieldDescription>{teamRoleDescriptions[role]}</FieldDescription>
          </Field>
        </FieldGroup>
      </div>

      <DrawerFooter className="flex-row justify-end">
        <DrawerClose render={<Button type="button" variant="outline" disabled={saving} />}>
          Cancelar
        </DrawerClose>
        <Button type="submit" disabled={saving}>
          {saving && <Spinner />}
          {saving ? "Invitando..." : "Invitar"}
        </Button>
      </DrawerFooter>
    </form>
  );
}
