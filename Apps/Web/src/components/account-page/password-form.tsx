"use client";

import { useEffect, useState, useTransition, type SubmitEvent } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { CheckmarkCircle02Icon, CircleIcon } from "@hugeicons/core-free-icons";
import { changePassword } from "@/actions/account-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { FieldGroup } from "@/components/ui/field";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { PASSWORD_MAX_LENGTH, passwordRules } from "@/lib/api/account";
import AccountField from "./account-field";

type PasswordErrors = { current?: string; next?: string; confirmation?: string };

export default function PasswordForm() {
  const [saving, startSaving] = useTransition();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const [errors, setErrors] = useState<PasswordErrors>({});
  const [error, setError] = useState<string | null>(null);

  function clear() {
    setCurrent("");
    setNext("");
    setConfirmation("");
  }

  // Next.js conserva el estado de las páginas visitadas: al salir no debe quedar lo escrito.
  useEffect(() => clear, []);

  function validate(): PasswordErrors {
    const result: PasswordErrors = {};
    if (!current.trim()) result.current = "Escribe tu contraseña actual.";
    if (!passwordRules.every((rule) => rule.test(next))) {
      result.next = "La nueva contraseña no cumple los requisitos.";
    }
    if (next !== confirmation) result.confirmation = "Las contraseñas no coinciden.";
    return result;
  }

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    const nextErrors = validate();
    setErrors(nextErrors);
    setError(null);
    const firstInvalid = (["current", "next", "confirmation"] as const).find(
      (field) => nextErrors[field],
    );
    if (firstInvalid) {
      document.getElementById(`password-${firstInvalid}`)?.focus();
      return;
    }

    startSaving(async () => {
      try {
        const result = await changePassword({ currentPassword: current, newPassword: next });
        if (!result.ok) {
          setError(result.error);
          return;
        }
        clear();
        toast.add({ title: "Contraseña actualizada", type: "success" });
      } catch {
        setError("No se pudo conectar con el servidor.");
      }
    });
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>
          <h2>Contraseña</h2>
        </CardTitle>
        <CardDescription>
          Al cambiarla, las sesiones abiertas en otros dispositivos siguen activas hasta que venzan.
        </CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit} noValidate>
          <FieldGroup>
            {error && (
              <Alert variant="destructive">
                <AlertTitle>No se pudo cambiar la contraseña</AlertTitle>
                <AlertDescription>{error}</AlertDescription>
              </Alert>
            )}
            <AccountField
              id="password-current"
              label="Contraseña actual"
              type="password"
              required
              autoComplete="current-password"
              value={current}
              onChange={(event) => {
                setCurrent(event.target.value);
                setErrors((previous) => ({ ...previous, current: undefined }));
              }}
              error={errors.current}
              disabled={saving}
            />
            <AccountField
              id="password-next"
              label="Nueva contraseña"
              type="password"
              required
              autoComplete="new-password"
              maxLength={PASSWORD_MAX_LENGTH}
              value={next}
              onChange={(event) => {
                setNext(event.target.value);
                setErrors((previous) => ({
                  ...previous,
                  next: undefined,
                  confirmation: undefined,
                }));
              }}
              error={errors.next}
              aria-details="password-rules"
              disabled={saving}
            />
            <ul id="password-rules" className="grid gap-1 text-muted-foreground sm:grid-cols-2">
              {passwordRules.map(({ label, test }) => {
                const met = test(next);
                return (
                  <li key={label} className="flex items-center gap-1.5">
                    <HugeiconsIcon
                      icon={met ? CheckmarkCircle02Icon : CircleIcon}
                      strokeWidth={2}
                      className={met ? "size-3.5 text-emerald-600" : "size-3.5"}
                      aria-hidden="true"
                    />
                    {label}
                    {met && <span className="sr-only">(cumplido)</span>}
                  </li>
                );
              })}
            </ul>
            <AccountField
              id="password-confirmation"
              label="Confirmar nueva contraseña"
              type="password"
              required
              autoComplete="new-password"
              maxLength={PASSWORD_MAX_LENGTH}
              value={confirmation}
              onChange={(event) => {
                setConfirmation(event.target.value);
                setErrors((previous) => ({ ...previous, confirmation: undefined }));
              }}
              error={errors.confirmation}
              disabled={saving}
            />
            <Button type="submit" className="self-end" disabled={saving}>
              {saving && <Spinner />}
              {saving ? "Guardando..." : "Cambiar contraseña"}
            </Button>
          </FieldGroup>
        </form>
      </CardContent>
    </Card>
  );
}
