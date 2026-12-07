import { Suspense } from "react";
import { Notification01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { DataError } from "@/components/data-error";
import { NotificationsWorkspace } from "@/components/notifications/notifications-workspace";
import { Empty, EmptyHeader, EmptyMedia, EmptyTitle } from "@/components/ui/empty";
import { Spinner } from "@/components/ui/spinner";
import { serverNotifications } from "@/lib/api/server";
import {
  NotificationType,
  type GetNotificationsQuery,
} from "@/lib/api/notifications";

type SearchParams = Promise<Record<string, string | string[] | undefined>>;

function first(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

function positiveInteger(value: string | undefined, fallback: number): number {
  const parsed = Number(value);
  return Number.isInteger(parsed) && parsed > 0 ? parsed : fallback;
}

function parseQuery(params: Record<string, string | string[] | undefined>): {
  query: GetNotificationsQuery;
  filter: "all" | "unread" | "read";
} {
  const filterValue = first(params.filter);
  const filter = filterValue === "unread" || filterValue === "read" ? filterValue : "all";
  const typeValue = Number(first(params.type));
  const type =
    Number.isInteger(typeValue) && typeValue in NotificationType
      ? (typeValue as NotificationType)
      : undefined;

  return {
    filter,
    query: {
      Page: positiveInteger(first(params.page), 1),
      PageSize: 20,
      IsRead: filter === "unread" ? false : filter === "read" ? true : undefined,
      Type: type,
    },
  };
}

async function NotificationsData({ searchParams }: { searchParams: SearchParams }) {
  const { query, filter } = parseQuery(await searchParams);

  try {
    const [notifications, unread] = await Promise.all([
      serverNotifications.list(query),
      serverNotifications.unreadCount(),
    ]);
    return (
      <NotificationsWorkspace
        notifications={notifications}
        query={query}
        filter={filter}
        unreadCount={unread.count}
      />
    );
  } catch (error) {
    return <DataError error={error} title="Error al cargar las notificaciones" />;
  }
}

export const metadata = { title: "Notificaciones · TaskFlow" };

export default function Page({ searchParams }: { searchParams: SearchParams }) {
  return (
    <main className="@container/main flex flex-1 flex-col gap-6 px-4 py-6 lg:px-6">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Notification01Icon} size={30} />
          Notificaciones
        </h1>
        <p className="text-muted-foreground">
          Revisa menciones, invitaciones y novedades de tus equipos.
        </p>
      </header>
      <Suspense
        fallback={
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <Spinner />
              </EmptyMedia>
              <EmptyTitle>Cargando notificaciones...</EmptyTitle>
            </EmptyHeader>
          </Empty>
        }
      >
        <NotificationsData searchParams={searchParams} />
      </Suspense>
    </main>
  );
}
