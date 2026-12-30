import NotificationsBell from "@/components/notifications-bell";
import QuickCreateButton from "@/components/quick-create/quick-create-button";
import { QuickCreateProvider } from "@/components/quick-create/quick-create-provider";
import RealtimeConnection from "@/components/realtime/realtime-connection";
import { AppSidebar } from "@/components/sidebar/app-sidebar";
import TimeZoneSync from "@/components/time-zone-sync";
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group";
import { Separator } from "@/components/ui/separator";
import { SidebarInset, SidebarProvider, SidebarTrigger } from "@/components/ui/sidebar";
import { getUnreadCount } from "@/lib/api/notifications-page";
import { getUser, UserResponse } from "@/lib/api/users";
import { getWorkspace, getWorkspaceProjects } from "@/lib/api/workspace";
import { Search01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Suspense } from "react";

async function AuthenticatedSidebar() {
  const workspaceRequest = Promise.all([getWorkspace(), getWorkspaceProjects()]);
  let email = "";
  let name = "";
  let profilePhotoUrl: string | null = null;
  let me: UserResponse | null = null;

  try {
    me = await getUser.me();
    if (me.email) email = me.email.trim();
    if (me.fullName?.trim()) name = me.fullName.trim();
    else if (me.name?.trim())
      name = [me.name, me.firstSurname, me.secondSurname].filter(Boolean).join(" ").trim();
    profilePhotoUrl = me.profilePhotoUrl ?? null;
  } catch {
    // sin backend o sin token: usamos lo del JWT
  }

  const user = {
    name: name || email.split("@")[0] || "Usuario",
    email,
    profilePhotoUrl,
  };

  const [workspace, projects] = await workspaceRequest;
  return (
    <>
      {me && <TimeZoneSync key={me.id} timeZone={me.timeZone} />}
      <AppSidebar user={user} workspace={workspace} projects={projects} />
    </>
  );
}

async function UnreadBell() {
  const unread = await getUnreadCount();
  return <NotificationsBell counter={unread.ok ? { unread: unread.data } : undefined} />;
}

export default function AppLayout({ children }: LayoutProps<"/">) {
  return (
    <SidebarProvider>
      <RealtimeConnection />
      <Suspense
        fallback={<AppSidebar user={undefined} workspace={undefined} projects={undefined} />}
      >
        <AuthenticatedSidebar />
      </Suspense>
      <QuickCreateProvider>
        <SidebarInset className="min-w-0">
          <header className="flex h-16 shrink-0 items-center justify-between gap-2">
            <div className="flex min-w-0 flex-1 items-center gap-2 px-4">
              <SidebarTrigger className="-ml-1" />
              <Separator
                orientation="vertical"
                className="mr-2 data-vertical:h-4 data-vertical:self-auto"
              />
              <InputGroup className="w-full max-w-sm">
                <InputGroupInput placeholder="Buscar..." />
                <InputGroupAddon>
                  <HugeiconsIcon icon={Search01Icon} />
                </InputGroupAddon>
                {/*<InputGroupAddon align="inline-end">12 results</InputGroupAddon>*/}
              </InputGroup>
            </div>

            <QuickCreateButton />
            <Suspense fallback={<NotificationsBell loading />}>
              <UnreadBell />
            </Suspense>
          </header>

          <div className="flex flex-1 flex-col gap-4 p-4 pt-0">{children}</div>
        </SidebarInset>
      </QuickCreateProvider>
    </SidebarProvider>
  );
}
