import { ProfileForm } from "@/components/profile-form";
import { serverUsers } from "@/lib/api/users";

export const metadata = { title: "Editar perfil · TaskFlow" };

export const instant = false;

export default async function ProfilePage() {
  const user = await loadProfile();

  return (
    <div className="mx-auto flex w-full max-w-2xl flex-col gap-6">
      <div className="flex flex-col gap-1">
        <h1 className="text-2xl font-semibold tracking-tight">Editar perfil</h1>
        <p className="text-sm text-muted-foreground">
          Actualiza tu foto, nombre, correo, número y contraseña.
        </p>
      </div>
      <ProfileForm user={user} />
    </div>
  );
}

async function loadProfile() {
  try {
    return await serverUsers.me();
  } catch {
    // sin backend/sesión: formulario vacío
    return {
      id: "",
      name: null,
      firstSurname: null,
      secondSurname: null,
      fullName: null,
      email: "",
      phoneNumber: null,
      profilePhotoUrl: null,
      createdAt: "",
      updatedAt: "",
    };
  }
}
