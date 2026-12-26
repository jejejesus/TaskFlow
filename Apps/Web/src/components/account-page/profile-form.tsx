"use client";

import { useState, useTransition, type ChangeEvent, type SubmitEvent } from "react";
import { useRouter } from "next/navigation";
import { updateProfile } from "@/actions/account-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { FieldGroup } from "@/components/ui/field";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import {
  PROFILE_MAX_LENGTHS,
  toProfileValues,
  type ProfileValues,
  type UserResponse,
} from "@/lib/api/account";
import AccountField from "./account-field";
import ProfilePhotoPreview from "./profile-photo-preview";

type ProfileField = keyof ProfileValues;
type ProfileErrors = Partial<Record<ProfileField, string>>;

const FIELDS = Object.keys(PROFILE_MAX_LENGTHS) as ProfileField[];

function validate(values: ProfileValues): ProfileErrors {
  const errors: ProfileErrors = {};
  if (!values.name.trim()) errors.name = "El nombre es obligatorio.";
  if (!values.firstSurname.trim()) errors.firstSurname = "El primer apellido es obligatorio.";
  if (!values.email.trim()) errors.email = "El correo es obligatorio.";
  return errors;
}

export default function ProfileForm({ user }: { user: UserResponse }) {
  const router = useRouter();
  const [saving, startSaving] = useTransition();
  // Lo último que guardó la API, para enviar solo lo que cambió.
  const [saved, setSaved] = useState(() => toProfileValues(user));
  const [values, setValues] = useState(saved);
  const [errors, setErrors] = useState<ProfileErrors>({});
  const [error, setError] = useState<string | null>(null);

  const changedFields = FIELDS.filter((field) => values[field].trim() !== saved[field]);
  const emailChanged = values.email.trim().toLowerCase() !== saved.email.toLowerCase();

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;

    const nextErrors = validate(values);
    setErrors(nextErrors);
    setError(null);
    const firstInvalid = FIELDS.find((field) => nextErrors[field]);
    if (firstInvalid) {
      document.getElementById(`profile-${firstInvalid}`)?.focus();
      return;
    }

    const changes = Object.fromEntries(changedFields.map((field) => [field, values[field]]));
    startSaving(async () => {
      try {
        const result = await updateProfile(changes);
        if (!result.ok) {
          setError(result.error);
          return;
        }
        // La API normaliza algunos datos, como el teléfono.
        const next = toProfileValues(result.data);
        setSaved(next);
        setValues(next);
        toast.add({ title: "Perfil actualizado", type: "success" });
        // Actualiza el nombre, el correo y la foto de la barra lateral.
        router.refresh();
      } catch {
        setError("No se pudo conectar con el servidor.");
      }
    });
  }

  function fieldProps(field: ProfileField) {
    return {
      id: `profile-${field}`,
      value: values[field],
      onChange: (event: ChangeEvent<HTMLInputElement>) => {
        setValues((current) => ({ ...current, [field]: event.target.value }));
        setErrors((current) => ({ ...current, [field]: undefined }));
      },
      maxLength: PROFILE_MAX_LENGTHS[field],
      error: errors[field],
      disabled: saving,
    };
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>
          <h2>Perfil</h2>
        </CardTitle>
        <CardDescription>
          Tu nombre, correo y foto son visibles para los integrantes de tus equipos.
        </CardDescription>
      </CardHeader>
      <CardContent>
        <form onSubmit={handleSubmit} noValidate>
          <FieldGroup>
            {error && (
              <Alert variant="destructive">
                <AlertTitle>No se pudo guardar el perfil</AlertTitle>
                <AlertDescription>{error}</AlertDescription>
              </Alert>
            )}
            <ProfilePhotoPreview
              url={values.profilePhotoUrl.trim()}
              name={`${values.name} ${values.firstSurname}`}
            />
            <AccountField
              {...fieldProps("profilePhotoUrl")}
              label="Foto"
              type="url"
              placeholder="https://"
              autoComplete="photo"
              description="Dirección web de la imagen. Déjala vacía para mostrar tus iniciales."
            />
            <AccountField
              {...fieldProps("name")}
              label="Nombre(s)"
              required
              autoComplete="given-name"
            />
            <div className="grid gap-4 sm:grid-cols-2">
              <AccountField
                {...fieldProps("firstSurname")}
                label="Primer apellido"
                required
                autoComplete="family-name"
              />
              <AccountField
                {...fieldProps("secondSurname")}
                label="Segundo apellido"
                autoComplete="off"
              />
            </div>
            <AccountField
              {...fieldProps("email")}
              label="Correo"
              type="email"
              required
              autoComplete="email"
              description={
                emailChanged
                  ? "Iniciarás sesión con este correo. Las invitaciones pendientes enviadas al anterior dejarán de aparecer."
                  : "Es el correo con el que inicias sesión."
              }
            />
            <AccountField
              {...fieldProps("phoneNumber")}
              label="Teléfono"
              type="tel"
              autoComplete="tel"
            />
            <Button
              type="submit"
              className="self-end"
              disabled={saving || changedFields.length === 0}
            >
              {saving && <Spinner />}
              {saving ? "Guardando..." : "Guardar cambios"}
            </Button>
          </FieldGroup>
        </form>
      </CardContent>
    </Card>
  );
}
