"use client";

import { useActionState, useState, SubmitEvent } from "react";
import Link from "next/link";
import { registerAction } from "@/actions/auth-actions";
import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Alert, AlertTitle } from "@/components/ui/alert";
import { AlertCircleIcon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";

export default function RegisterForm() {
  const [state, action, pending] = useActionState(registerAction, null);
  const [clientError, setClientError] = useState<string | null>(null);

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    setClientError(null);
    const form = event.currentTarget;
    const password = (form.elements.namedItem("password") as HTMLInputElement).value;
    const confirmation = (form.elements.namedItem("confirmPassword") as HTMLInputElement).value;
    if (password !== confirmation) {
      event.preventDefault();
      setClientError("Las contraseñas no coinciden.");
    }
  }
  return (
    <form action={action} onSubmit={handleSubmit}>
      <FieldGroup>
        {(clientError || state?.error) && (
          <Alert variant="destructive" className="max-w-md">
            <HugeiconsIcon icon={AlertCircleIcon} strokeWidth={2} />
            <AlertTitle>{clientError || state?.error}</AlertTitle>
          </Alert>
        )}

        <Field>
          <FieldLabel htmlFor="name">Nombre(s)</FieldLabel>
          <Input
            id="name"
            name="name"
            type="name"
            required
            disabled={pending}
            autoComplete="name"
          />
        </Field>

        <div className="grid grid-cols-2 gap-4">
          <Field>
            <FieldLabel htmlFor="firstSurname">Primer apellido</FieldLabel>
            <Input
              id="firstSurname"
              name="firstSurname"
              type="firstSurname"
              required
              disabled={pending}
              autoComplete="firstSurname"
            />
          </Field>

          <Field>
            <FieldLabel htmlFor="secondSurname">Segundo apellido</FieldLabel>
            <Input
              id="secondSurname"
              name="secondSurname"
              type="secondSurname"
              disabled={pending}
              autoComplete="secondSurname"
            />
          </Field>
        </div>

        <Field>
          <FieldLabel htmlFor="email">Correo electrónico</FieldLabel>
          <Input
            id="email"
            name="email"
            type="email"
            placeholder="m@example.com"
            required
            disabled={pending}
            autoComplete="email"
          />
        </Field>

        <Field>
          <FieldLabel htmlFor="password">Contraseña</FieldLabel>
          <Input
            id="password"
            name="password"
            type="password"
            required
            disabled={pending}
            autoComplete="new-password"
          />
        </Field>

        <Field>
          <FieldLabel htmlFor="confirm-password">Confirmar contraseña</FieldLabel>
          <Input
            id="confirm-password"
            name="confirmPassword"
            type="password"
            required
            disabled={pending}
            autoComplete="new-password"
          />
        </Field>

        <Field>
          <Button type="submit" disabled={pending} className="w-full">
            {pending ? (
              <>
                <Spinner />
                Creando cuenta"
              </>
            ) : (
              <>Registrarse</>
            )}
          </Button>

          <FieldDescription className="text-center">
            ¿Ya tienes una cuenta?{" "}
            <Link href={"/login"} className="underline underline-offset-4 hover:text-primary">
              inicia sesión
            </Link>
          </FieldDescription>
        </Field>
      </FieldGroup>
    </form>
  );
}
