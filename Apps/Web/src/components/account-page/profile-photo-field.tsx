"use client";

import { useRef, useState, useTransition, type ChangeEvent } from "react";
import { useRouter } from "next/navigation";
import { removeProfilePhoto, uploadProfilePhoto } from "@/actions/account-actions";
import ConfirmPopover from "@/components/confirm-popover";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import { getPhotoError, PHOTO_TYPES } from "@/lib/api/account";
import { getInitials } from "@/lib/util/initials";

/** La foto se guarda al elegirla o quitarla, sin esperar al resto del perfil. */
export default function ProfilePhotoField({
  photoUrl: initialPhotoUrl,
  name,
}: {
  photoUrl: string | null;
  name: string;
}) {
  const router = useRouter();
  const inputRef = useRef<HTMLInputElement>(null);
  const uploadRef = useRef<HTMLButtonElement>(null);
  const removeRef = useRef<HTMLButtonElement>(null);
  const [uploading, startUploading] = useTransition();
  const [photoUrl, setPhotoUrl] = useState(initialPhotoUrl);
  const [error, setError] = useState<string | null>(null);
  const [confirmingRemoval, setConfirmingRemoval] = useState(false);

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    // Permite volver a elegir el mismo archivo después de un error.
    event.target.value = "";
    if (!file) return;

    const fileError = getPhotoError(file);
    setError(fileError);
    if (fileError) return;

    const formData = new FormData();
    formData.set("photo", file);
    startUploading(async () => {
      try {
        const result = await uploadProfilePhoto(formData);
        if (!result.ok) {
          setError(result.error);
          return;
        }
        setPhotoUrl(result.data.profilePhotoUrl);
        toast.add({ title: "Foto actualizada", type: "success" });
        router.refresh();
      } catch {
        setError("No se pudo subir la foto. Inténtalo de nuevo.");
      }
    });
  }

  return (
    <div className="flex items-center gap-4">
      <Avatar className="size-16">
        {photoUrl && <AvatarImage src={photoUrl} alt="Tu foto de perfil" />}
        <AvatarFallback className="text-xl">{getInitials(name)}</AvatarFallback>
      </Avatar>
      <div className="flex min-w-0 flex-col gap-1.5">
        <div className="flex flex-wrap gap-2">
          <Button
            ref={uploadRef}
            type="button"
            variant="outline"
            disabled={uploading}
            aria-describedby="profile-photo-help"
            onClick={() => inputRef.current?.click()}
          >
            {uploading && <Spinner />}
            {uploading ? "Subiendo..." : photoUrl ? "Cambiar foto" : "Subir foto"}
          </Button>
          {photoUrl && (
            <Button
              ref={removeRef}
              type="button"
              variant="ghost"
              disabled={uploading}
              onClick={() => setConfirmingRemoval(true)}
            >
              Quitar
            </Button>
          )}
        </div>
        <input
          ref={inputRef}
          type="file"
          accept={PHOTO_TYPES.join(",")}
          aria-label="Foto de perfil"
          hidden
          onChange={handleFileChange}
        />
        <p id="profile-photo-help" className="text-xs/relaxed text-muted-foreground">
          JPEG, PNG o WebP de hasta 5 MB. Se guarda al elegirla.
        </p>
        {error && (
          <p role="alert" className="text-xs/relaxed text-destructive">
            {error}
          </p>
        )}
      </div>
      <ConfirmPopover
        open={confirmingRemoval}
        onOpenChange={setConfirmingRemoval}
        anchor={removeRef}
        align="start"
        title="Quitar foto"
        description="Se eliminará tu foto y se mostrarán tus iniciales."
        confirmLabel="Quitar"
        onConfirm={removeProfilePhoto}
        onConfirmed={() => {
          setPhotoUrl(null);
          setError(null);
          // El botón "Quitar" desaparece, así que el foco pasa al de subir.
          uploadRef.current?.focus();
          toast.add({ title: "Foto eliminada", type: "success" });
          router.refresh();
        }}
      />
    </div>
  );
}
