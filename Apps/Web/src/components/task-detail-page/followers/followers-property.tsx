"use client";

import { useOptimistic, useTransition } from "react";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { Notification01Icon, NotificationOff01Icon } from "@hugeicons/core-free-icons";
import { setTaskFollowing } from "@/actions/followers-actions";
import TaskAssignees, { AssigneeAvatar } from "@/components/task-assignees";
import { Button } from "@/components/ui/button";
import { Popover, PopoverContent, PopoverTitle, PopoverTrigger } from "@/components/ui/popover";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import type { TaskFollowerResponse, TaskFollowersResponse } from "@/lib/api/followers";
import TaskProperty from "../task-property";

/** Quiénes siguen la tarea, con el botón para seguirla o dejar de hacerlo. */
export default function FollowersProperty({
  taskId,
  result,
}: {
  taskId: string;
  result: ActionResult<TaskFollowersResponse>;
}) {
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  // El botón cambia de inmediato y regresa solo si la API lo rechaza.
  const [following, setFollowing] = useOptimistic(result.ok && result.data.isFollowing);

  function reload() {
    startTransition(() => router.refresh());
  }

  function handleToggle() {
    if (pending) return;
    const next = !following;

    startTransition(async () => {
      setFollowing(next);
      const response = await setTaskFollowing(taskId, next).catch(() => null);

      if (response?.ok) {
        reload();
      } else {
        toast.add({
          title: next ? "No se pudo seguir la tarea" : "No se pudo dejar de seguir la tarea",
          description: response?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  if (!result.ok) {
    return (
      <TaskProperty label="Seguidores">
        <span className="text-destructive" role="alert">
          No se pudieron cargar
        </span>
        <Button variant="outline" size="sm" disabled={pending} onClick={reload}>
          Reintentar
        </Button>
      </TaskProperty>
    );
  }

  return (
    <TaskProperty label="Seguidores">
      <FollowersList followers={result.data.followers} />
      <Button variant="outline" size="sm" aria-disabled={pending} onClick={handleToggle}>
        <HugeiconsIcon
          icon={following ? NotificationOff01Icon : Notification01Icon}
          strokeWidth={2}
          data-icon="inline-start"
        />
        {following ? "Dejar de seguir" : "Seguir"}
      </Button>
    </TaskProperty>
  );
}

function FollowersList({ followers }: { followers: TaskFollowerResponse[] }) {
  if (followers.length === 0) return "Nadie la sigue";

  const count = followers.length === 1 ? "1 seguidor" : `${followers.length} seguidores`;

  return (
    <Popover>
      <PopoverTrigger
        aria-label={`Ver ${count}`}
        className="rounded-full p-0.5 outline-none focus-visible:ring-2 focus-visible:ring-ring"
      >
        <TaskAssignees assignees={followers} label="Seguidores" />
      </PopoverTrigger>
      <PopoverContent align="start" className="max-h-72 overflow-y-auto">
        <PopoverTitle>{count}</PopoverTitle>
        <ul className="flex flex-col gap-1.5 text-sm">
          {followers.map((follower) => (
            <li key={follower.userId} className="flex min-w-0 items-center gap-2">
              <AssigneeAvatar assignee={follower} />
              <span className="min-w-0 wrap-anywhere">{follower.name}</span>
            </li>
          ))}
        </ul>
      </PopoverContent>
    </Popover>
  );
}
