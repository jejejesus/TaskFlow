"use client";

import { useOptimistic, useTransition } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  Settings01Icon,
  UnfoldMoreIcon,
  UserGroupIcon,
  UserIcon,
} from "@hugeicons/core-free-icons";
import { selectWorkspace } from "@/actions/workspace-actions";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import { Spinner } from "@/components/ui/spinner";
import { toast } from "@/components/ui/toast";
import type { ActionResult } from "@/lib/api/action-result";
import type { Workspace } from "@/lib/api/teams";
import { teamRoleLabels } from "@/lib/util/constants";

const PERSONAL = "personal";

/** Elige entre el espacio personal y los equipos. */
export function WorkspaceSwitcher({
  workspace,
}: {
  /** `undefined` mientras se carga. */
  workspace: ActionResult<Workspace> | undefined;
}) {
  const { isMobile, setOpenMobile } = useSidebar();
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const teams = workspace?.ok ? workspace.data.teams : [];
  const [selected, setSelected] = useOptimistic(
    (workspace?.ok && workspace.data.current?.id) || PERSONAL,
  );
  const team = teams.find((item) => item.id === selected);

  function handleSelect(next: string) {
    if (next === selected) return;
    startTransition(async () => {
      setSelected(next);
      const result = await selectWorkspace(next === PERSONAL ? null : next).catch(() => null);
      if (result?.ok) {
        startTransition(() => router.refresh());
      } else {
        toast.add({
          title: "No se pudo cambiar de espacio",
          description: result?.error ?? "No se pudo conectar con el servidor.",
          type: "error",
          priority: "high",
        });
      }
    });
  }

  if (!workspace) {
    return (
      <div className="flex h-12 items-center gap-2 p-2 group-data-[collapsible=icon]:p-0">
        <Skeleton className="size-8 shrink-0" />
        <Skeleton className="h-4 w-28 group-data-[collapsible=icon]:hidden" />
      </div>
    );
  }

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={<SidebarMenuButton size="lg" className="aria-expanded:bg-muted" />}
            aria-label={`Espacio de trabajo: ${team?.name ?? "Personal"}`}
          >
            <div className="flex aspect-square size-8 items-center justify-center rounded-lg border bg-background">
              {isPending ? (
                <Spinner />
              ) : (
                <HugeiconsIcon
                  icon={team ? UserGroupIcon : UserIcon}
                  strokeWidth={2}
                  className="size-4"
                />
              )}
            </div>
            <div className="grid flex-1 text-left text-sm leading-tight">
              <span className="truncate font-medium">{team?.name ?? "Personal"}</span>
              <span className="truncate text-xs text-muted-foreground">
                {team ? teamRoleLabels[team.currentUserRole] : "Solo tú"}
              </span>
            </div>
            <HugeiconsIcon icon={UnfoldMoreIcon} strokeWidth={2} className="ml-auto size-4" />
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="min-w-56"
            side={isMobile ? "bottom" : "right"}
            align="start"
          >
            <DropdownMenuGroup>
              <DropdownMenuLabel>Espacio de trabajo</DropdownMenuLabel>
              <DropdownMenuRadioGroup value={selected} onValueChange={handleSelect}>
                <DropdownMenuRadioItem value={PERSONAL} closeOnClick>
                  <HugeiconsIcon icon={UserIcon} />
                  Personal
                </DropdownMenuRadioItem>
                {teams.map((item) => (
                  <DropdownMenuRadioItem key={item.id} value={item.id} closeOnClick>
                    <HugeiconsIcon icon={UserGroupIcon} />
                    <span className="max-w-60 truncate">{item.name}</span>
                  </DropdownMenuRadioItem>
                ))}
              </DropdownMenuRadioGroup>
              {!workspace.ok && (
                <p role="alert" className="px-2 py-1 text-xs text-destructive">
                  No se pudieron cargar los equipos.
                </p>
              )}
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuItem render={<Link href="/teams" />} onClick={() => setOpenMobile(false)}>
              <HugeiconsIcon icon={Settings01Icon} />
              Gestionar equipos
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}
