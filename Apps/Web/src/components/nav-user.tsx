"use client";

import Link from "next/link";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { HugeiconsIcon } from "@hugeicons/react";
import { logoutAction } from "@/actions/auth-actions";
import {
  UnfoldMoreIcon,
  User02Icon,
  NotificationIcon,
  LogoutIcon,
  Clock01Icon,
  Settings01Icon,
} from "@hugeicons/core-free-icons";

export function NavUser({
  user,
}: {
  user: {
    name: string;
    email: string;
    profilePhotoUrl?: string | null;
  };
}) {
  const { isMobile } = useSidebar();
  const initials =
    user.name
      .split(/[\s._-]+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => Array.from(part)[0])
      .join("")
      .toUpperCase() || "U";

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={<SidebarMenuButton size="lg" className="aria-expanded:bg-muted" />}
          >
            <Avatar>
              {user.profilePhotoUrl ? <AvatarImage src={user.profilePhotoUrl} alt={user.name} /> : null}
              <AvatarFallback>{initials}</AvatarFallback>
            </Avatar>
            <div className="grid flex-1 text-left text-sm leading-tight">
              <span className="truncate font-medium">{user.name}</span>
              <span className="truncate text-xs">{user.email}</span>
            </div>
            <HugeiconsIcon icon={UnfoldMoreIcon} strokeWidth={2} className="ml-auto size-4" />
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="w-fit"
            side={isMobile ? "bottom" : "right"}
            align="end"
            sideOffset={4}
          >
            <DropdownMenuGroup>
              <DropdownMenuLabel className="p-0 font-normal">
                <div className="flex items-center gap-2 px-1 py-1.5 text-left text-sm">
                  <Avatar>
                    {user.profilePhotoUrl ? <AvatarImage src={user.profilePhotoUrl} alt={user.name} /> : null}
                    <AvatarFallback>{initials}</AvatarFallback>
                  </Avatar>
                  <div className="grid flex-1 text-left text-sm leading-tight">
                    <span className="truncate font-medium">{user.name}</span>
                    <span className="truncate text-xs">{user.email}</span>
                  </div>
                </div>
              </DropdownMenuLabel>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            {/*<DropdownMenuGroup>
              <DropdownMenuItem>
                <HugeiconsIcon icon={SparklesIcon} strokeWidth={2} />
                Upgrade to Pro
              </DropdownMenuItem>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />*/}
            <DropdownMenuGroup>
              <DropdownMenuItem render={<Link href="/profile" />}>
                <HugeiconsIcon icon={User02Icon} strokeWidth={2} />
                Cuenta
              </DropdownMenuItem>
              <DropdownMenuItem render={<Link href="/notifications" />}>
                <HugeiconsIcon icon={NotificationIcon} strokeWidth={2} />
                Notificaciones
              </DropdownMenuItem>
              <DropdownMenuItem render={<Link href="/activity" />}>
                <HugeiconsIcon icon={Clock01Icon} strokeWidth={2} />
                Actividad reciente
              </DropdownMenuItem>
              <DropdownMenuItem render={<Link href="/settings/notifications" />}>
                <HugeiconsIcon icon={Settings01Icon} strokeWidth={2} />
                Preferencias de notificaciones
              </DropdownMenuItem>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => logoutAction()}>
              <HugeiconsIcon icon={LogoutIcon} strokeWidth={2} />
              Cerrar sesión
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}
