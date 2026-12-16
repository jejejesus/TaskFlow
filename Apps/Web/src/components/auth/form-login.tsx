"use client";

import { useActionState, useState, SubmitEvent } from "react";
import Link from "next/link";
import { loginAction } from "@/actions/auth-actions";
import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";

export default function LoginForm() {
  const [state, action, pending] = useActionState(loginAction, null);
  const [clientError, setClientError] = useState<string | null>(null);

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    setClientError(null);
  }

  return (
    <form action={action} onSubmit={handleSubmit}>
      <FieldGroup>
        {(clientError || state?.error) && (
          <div
            role="alert"
            className="rounded-md border border-destructive/20 bg-destructive/10 p-3 text-center text-sm font-medium text-destructive"
          >
            {clientError || state?.error}
          </div>
        )}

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
            autoComplete="current-password"
          />
        </Field>

        <Field>
          <Button type="submit" disabled={pending} className="w-full">
            {pending ? (
              <>
                <Spinner />
                Iniciando sesión
              </>
            ) : (
              <>Iniciar sesión</>
            )}
          </Button>

          <FieldDescription className="text-center">
            ¿No tienes una cuenta?{" "}
            <Link href={"/register"} className="underline underline-offset-4 hover:text-primary">
              regístrate
            </Link>
          </FieldDescription>
        </Field>
      </FieldGroup>
    </form>
  );
}
