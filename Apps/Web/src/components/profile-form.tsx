"use client";

import { useState, useTransition } from "react";
import { useRouter } from "next/navigation";
import { updateProfileAction } from "@/actions/profile-actions";
import type { UpdateProfileRequest, UserResponse } from "@/lib/api/users";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Button } from "@/components/ui/button";
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { toast } from "@/components/ui/toast";

function initials(name: string): string {
  return (
    name
      .split(/[\s._-]+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => Array.from(part)[0])
      .join("")
      .toUpperCase() || "U"
  );
}

export function ProfileForm({ user }: { user: UserResponse }) {
  return (
    <Tabs defaultValue="personal" className="w-full">
      <TabsList>
        <TabsTrigger value="personal">Datos personales</TabsTrigger>
        <TabsTrigger value="access">Acceso</TabsTrigger>
        <TabsTrigger value="security">Seguridad</TabsTrigger>
      </TabsList>

      <TabsContent value="personal" className="pt-4">
        <PersonalDataSection user={user} />
      </TabsContent>

      <TabsContent value="access" className="pt-4">
        <AccessSection user={user} />
      </TabsContent>

      <TabsContent value="security" className="pt-4">
        <SecuritySection />
      </TabsContent>
    </Tabs>
  );
}

/* -------------------------------------------------------------------- */
/* Sección: Datos personales                                             */
/* -------------------------------------------------------------------- */
function PersonalDataSection({ user }: { user: UserResponse }) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();

  const [name, setName] = useState(user.name ?? "");
  const [firstSurname, setFirstSurname] = useState(user.firstSurname ?? "");
  const [secondSurname, setSecondSurname] = useState(user.secondSurname ?? "");
  const [phoneNumber, setPhoneNumber] = useState(user.phoneNumber ?? "");
  const [profilePhotoUrl, setProfilePhotoUrl] = useState(user.profilePhotoUrl ?? "");

  const displayName = [name, firstSurname, secondSurname].filter(Boolean).join(" ") || user.email || "Usuario";

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const input: UpdateProfileRequest = {
      name: name.trim(),
      firstSurname: firstSurname.trim(),
      secondSurname: secondSurname.trim() === "" ? null : secondSurname.trim(),
      phoneNumber: phoneNumber.trim() === "" ? null : phoneNumber.trim(),
      profilePhotoUrl: profilePhotoUrl.trim() === "" ? null : profilePhotoUrl.trim(),
    };

    startTransition(async () => {
      const result = await updateProfileAction(input);

      if (!result.success) {
        toast.add({ title: "No se pudo guardar", description: result.error, type: "error", priority: "high" });
        return;
      }

      toast.add({ title: "Datos personales actualizados", type: "success" });
      router.refresh();
    });
  }

  return (
    <form className="flex flex-col gap-6" onSubmit={handleSubmit} noValidate>
      {/* Foto de perfil */}
      <div className="flex items-center gap-4">
        <Avatar size="lg">
          {profilePhotoUrl.trim() ? <AvatarImage src={profilePhotoUrl.trim()} alt={displayName} /> : null}
          <AvatarFallback>{initials(displayName)}</AvatarFallback>
        </Avatar>
        <div className="flex-1">
          <FieldLabel htmlFor="profilePhotoUrl">Foto de perfil</FieldLabel>
          <Input
            id="profilePhotoUrl"
            name="profilePhotoUrl"
            type="url"
            inputMode="url"
            placeholder="https://ejemplo.com/foto.png"
            value={profilePhotoUrl}
            onChange={(e) => setProfilePhotoUrl(e.target.value)}
            disabled={pending}
            autoComplete="photo"
          />
          <p className="mt-1 text-xs text-muted-foreground">URL de imagen. Déjalo vacío para quitar la foto.</p>
        </div>
      </div>

      <FieldGroup>
        <Field>
          <FieldLabel htmlFor="name">Nombre</FieldLabel>
          <Input id="name" name="name" value={name} onChange={(e) => setName(e.target.value)} disabled={pending} autoComplete="given-name" />
        </Field>
        <Field>
          <FieldLabel htmlFor="firstSurname">Primer apellido</FieldLabel>
          <Input id="firstSurname" name="firstSurname" value={firstSurname} onChange={(e) => setFirstSurname(e.target.value)} disabled={pending} autoComplete="family-name" />
        </Field>
        <Field>
          <FieldLabel htmlFor="secondSurname">Segundo apellido (opcional)</FieldLabel>
          <Input id="secondSurname" name="secondSurname" value={secondSurname} onChange={(e) => setSecondSurname(e.target.value)} disabled={pending} autoComplete="family-name" />
        </Field>
        <Field>
          <FieldLabel htmlFor="phoneNumber">Número de teléfono (opcional)</FieldLabel>
          <Input
            id="phoneNumber"
            name="phoneNumber"
            type="tel"
            inputMode="tel"
            placeholder="+34 600 123 456"
            value={phoneNumber}
            onChange={(e) => setPhoneNumber(e.target.value)}
            disabled={pending}
            autoComplete="tel"
          />
        </Field>
      </FieldGroup>

      <div>
        <Button type="submit" disabled={pending}>
          {pending ? <Spinner /> : null}
          Guardar datos personales
        </Button>
      </div>
    </form>
  );
}

/* -------------------------------------------------------------------- */
/* Sección: Acceso                                                       */
/* -------------------------------------------------------------------- */
function AccessSection({ user }: { user: UserResponse }) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const [email, setEmail] = useState(user.email ?? "");

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!email.trim()) {
      toast.add({ title: "El correo electrónico es obligatorio", type: "error", priority: "high" });
      return;
    }

    startTransition(async () => {
      const result = await updateProfileAction({ email: email.trim() });

      if (!result.success) {
        toast.add({ title: "No se pudo cambiar el correo", description: result.error, type: "error", priority: "high" });
        return;
      }

      toast.add({ title: "Correo electrónico actualizado", type: "success" });
      router.refresh();
    });
  }

  return (
    <form className="flex flex-col gap-6" onSubmit={handleSubmit} noValidate>
      <FieldGroup>
        <Field>
          <FieldLabel htmlFor="email">Correo electrónico</FieldLabel>
          <Input
            id="email"
            name="email"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            disabled={pending}
            autoComplete="email"
            required
          />
          <p className="mt-1 text-xs text-muted-foreground">Se usa para iniciar sesión.</p>
        </Field>
      </FieldGroup>

      <div>
        <Button type="submit" disabled={pending}>
          {pending ? <Spinner /> : null}
          Guardar correo
        </Button>
      </div>
    </form>
  );
}

/* -------------------------------------------------------------------- */
/* Sección: Seguridad                                                    */
/* -------------------------------------------------------------------- */
function SecuritySection() {
  const router = useRouter();
  const [pending, startTransition] = useTransition();

  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmNewPassword, setConfirmNewPassword] = useState("");

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (newPassword === "") {
      toast.add({ title: "Escribe tu nueva contraseña", type: "error", priority: "high" });
      return;
    }

    if (newPassword !== confirmNewPassword) {
      toast.add({ title: "Las contraseñas nuevas no coinciden", type: "error", priority: "high" });
      return;
    }

    startTransition(async () => {
      const result = await updateProfileAction({ currentPassword, newPassword });

      if (!result.success) {
        toast.add({ title: "No se pudo cambiar la contraseña", description: result.error, type: "error", priority: "high" });
        return;
      }

      toast.add({ title: "Contraseña actualizada", type: "success" });
      setCurrentPassword("");
      setNewPassword("");
      setConfirmNewPassword("");
      router.refresh();
    });
  }

  return (
    <form className="flex flex-col gap-6" onSubmit={handleSubmit} noValidate>
      <FieldGroup>
        <Field>
          <FieldLabel htmlFor="currentPassword">Contraseña actual</FieldLabel>
          <Input
            id="currentPassword"
            name="currentPassword"
            type="password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            disabled={pending}
            autoComplete="current-password"
          />
        </Field>
        <Field>
          <FieldLabel htmlFor="newPassword">Nueva contraseña</FieldLabel>
          <Input
            id="newPassword"
            name="newPassword"
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            disabled={pending}
            autoComplete="new-password"
          />
        </Field>
        <Field>
          <FieldLabel htmlFor="confirmNewPassword">Confirmar nueva contraseña</FieldLabel>
          <Input
            id="confirmNewPassword"
            name="confirmNewPassword"
            type="password"
            value={confirmNewPassword}
            onChange={(e) => setConfirmNewPassword(e.target.value)}
            disabled={pending}
            autoComplete="new-password"
          />
        </Field>
      </FieldGroup>

      <div>
        <Button type="submit" disabled={pending}>
          {pending ? <Spinner /> : null}
          Cambiar contraseña
        </Button>
      </div>
    </form>
  );
}
