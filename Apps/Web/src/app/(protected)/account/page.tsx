import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserCircleIcon } from "@hugeicons/core-free-icons";
import AccountView from "@/components/account-page/account-view";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import { toResult } from "@/lib/api/action-result";
import { serverNotifications } from "@/lib/api/server";
import { getUser } from "@/lib/api/users";

async function AccountData() {
  const [user, preferences] = await Promise.all([
    toResult(() => getUser.me()),
    toResult(() => serverNotifications.preferences()),
  ]);
  return <AccountView user={user} preferences={preferences} />;
}

export default function AccountPage() {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={UserCircleIcon} size={30} />
          Cuenta
        </h1>
      </header>
      <Suspense fallback={<ProjectsLoading label="Cargando cuenta..." />}>
        <AccountData />
      </Suspense>
    </main>
  );
}
