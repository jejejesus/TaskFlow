import { Suspense } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Notification01Icon } from "@hugeicons/core-free-icons";
import NotificationsView from "@/components/notifications-page/notifications-view";
import ProjectsError from "@/components/projects-page/projects-error";
import { ProjectsLoading } from "@/components/projects-page/projects-states";
import { toResult } from "@/lib/api/action-result";
import { NotificationType, type GetNotificationsQuery } from "@/lib/api/notifications";
import { getNotificationsPage, getUnreadCount } from "@/lib/api/notifications-page";

type SearchParams = PageProps<"/notifications">["searchParams"];

/** Ignora los valores no válidos de la URL. */
function parseQuery({ type, read, page }: Awaited<SearchParams>): GetNotificationsQuery {
  const Type = Number(type);
  const Page = Number(page);
  return {
    Type: Type in NotificationType ? Type : undefined,
    IsRead: read === "true" ? true : read === "false" ? false : undefined,
    PageSize: 20,
    Page: Number.isInteger(Page) && Page > 0 && Page <= 100_000 ? Page : 1,
  };
}

async function NotificationsData({ searchParams }: { searchParams: SearchParams }) {
  const query = parseQuery(await searchParams);
  const [result, unread] = await Promise.all([
    toResult(() => getNotificationsPage(query)),
    getUnreadCount(),
  ]);
  if (!result.ok) return <ProjectsError message={result.error} />;
  // Si el contador falla, se permite marcar todas de todos modos.
  return (
    <NotificationsView
      query={query}
      result={result.data}
      hasUnread={!unread.ok || unread.data > 0}
    />
  );
}

export default function NotificationsPage({ searchParams }: PageProps<"/notifications">) {
  return (
    <main className="flex min-h-0 flex-1 flex-col p-2">
      <header>
        <h1 className="flex gap-2 text-2xl font-semibold tracking-tight">
          <HugeiconsIcon icon={Notification01Icon} size={30} />
          Notificaciones
        </h1>
      </header>
      <Suspense fallback={<ProjectsLoading label="Cargando notificaciones..." />}>
        <NotificationsData searchParams={searchParams} />
      </Suspense>
    </main>
  );
}
