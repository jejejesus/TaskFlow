import { AppSidebar } from "@/components/app-sidebar";
import { NotificationMenu } from "@/components/notifications/notification-menu";
import { Separator } from "@/components/ui/separator";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "@/components/ui/sidebar";
import { serverUsers, type UserResponse } from "@/lib/api/users";
import { cookies } from "next/headers";
import { Suspense } from "react";

async function AuthenticatedSidebar() {
  const token = (await cookies()).get("auth_token")?.value;
  let email = "";
  let name = "";

  // Valores por defecto desde el JWT (sin verificar firma; solo para UI).
  try {
    const payload = token?.split(".")[1];
    if (payload) {
      const claims = JSON.parse(Buffer.from(payload, "base64url").toString("utf8")) as {
        email?: unknown;
        name?: unknown;
      } | null;
      if (typeof claims?.email === "string") email = claims.email.trim();
      if (typeof claims?.name === "string") name = claims.name.trim();
    }
  } catch {}

  // Perfil real desde el backend (nombre, correo, foto de perfil).
  let profilePhotoUrl: string | null = null;
  try {
    const me: UserResponse = await serverUsers.me();
    if (me.email) email = me.email.trim();
    if (me.fullName?.trim()) name = me.fullName.trim();
    else if (me.name?.trim()) name = [me.name, me.firstSurname, me.secondSurname].filter(Boolean).join(" ").trim();
    profilePhotoUrl = me.profilePhotoUrl ?? null;
  } catch {
    // sin backend o sin token: usamos lo del JWT
  }

  const user = {
    name: name || email.split("@")[0] || "Usuario",
    email,
    profilePhotoUrl,
  };
  return <AppSidebar user={user} />;
}

export default function SidebarLayout({ children }: { children: React.ReactNode }) {
  return (
    <SidebarProvider>
      <Suspense fallback={<AppSidebar user={{ name: "Usuario", email: "" }} />}>
        <AuthenticatedSidebar />
      </Suspense>
      <SidebarInset>
        <header className="flex h-16 shrink-0 items-center gap-2 px-4">
          <SidebarTrigger className="-ml-1" />
          <Separator
            orientation="vertical"
            className="mr-2 data-vertical:h-4 data-vertical:self-auto"
          />
          <div className="ml-auto flex items-center gap-1">
            <NotificationMenu />
          </div>
        </header>
        <div className="flex flex-1 flex-col gap-4 p-4 pt-0">{children}</div>
      </SidebarInset>
    </SidebarProvider>
  );
}
