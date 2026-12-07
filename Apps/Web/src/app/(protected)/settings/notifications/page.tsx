import { Suspense } from "react";
import { Settings01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { DataError } from "@/components/data-error";
import { NotificationPreferencesForm } from "@/components/notifications/notification-preferences-form";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { serverNotifications } from "@/lib/api/server";

async function PreferencesData() {
  try {
    const preferences = await serverNotifications.preferences();
    return <NotificationPreferencesForm preferences={preferences} />;
  } catch (error) {
    return <DataError error={error} title="Error al cargar las preferencias" />;
  }
}

export const metadata = { title: "Preferencias de notificaciones · TaskFlow" };

export default function Page() {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Settings01Icon} size={30} />
          Preferencias de notificaciones
        </h1>
        <p className="text-muted-foreground">
          Elige qué novedades quieres recibir por correo electrónico.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando preferencias...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <PreferencesData />
      </Suspense>
    </main>
  );
}
