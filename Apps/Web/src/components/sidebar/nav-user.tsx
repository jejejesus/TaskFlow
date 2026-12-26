"use client";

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
import {
  UnfoldMoreIcon,
  UserCircleIcon,
  Wrench01Icon,
  LogoutIcon,
} from "@hugeicons/core-free-icons";
import Link from "next/link";
import { logoutAction } from "@/actions/auth-actions";
import { getInitials } from "@/lib/util/initials";
import { Skeleton } from "../ui/skeleton";

export function NavUser({
  user,
}: {
  user: { name: string; email: string; profilePhotoUrl?: string | null } | undefined;
}) {
  const { isMobile, setOpenMobile } = useSidebar();

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={<SidebarMenuButton size="lg" className="aria-expanded:bg-muted" />}
          >
            {user ? (
              <>
                <Avatar>
                  {user.profilePhotoUrl ? (
                    <AvatarImage src={user.profilePhotoUrl} alt={user.name} />
                  ) : null}
                  <AvatarFallback>{getInitials(user.name)}</AvatarFallback>
                </Avatar>
                <div className="grid flex-1 text-left text-sm leading-tight">
                  <span className="truncate font-medium">{user.name}</span>
                  <span className="truncate text-xs">{user.email}</span>
                </div>
              </>
            ) : (
              <>
                <Skeleton className="h-8 w-8 rounded-full" />
                <div className="grid flex-1 gap-1 leading-tight">
                  <Skeleton className="h-4 w-37.5" />
                  <Skeleton className="h-4 w-25" />
                </div>
              </>
            )}
            <HugeiconsIcon icon={UnfoldMoreIcon} strokeWidth={2} className="ml-auto size-4" />
          </DropdownMenuTrigger>
          <DropdownMenuContent
            className="min-w-56 rounded-lg"
            side={isMobile ? "bottom" : "right"}
            align="end"
            sideOffset={4}
          >
            <DropdownMenuGroup>
              <DropdownMenuLabel className="p-0 font-normal">
                <div className="flex items-center gap-2 px-1 py-1.5 text-left text-sm">
                  <div className="grid flex-1 text-left text-sm leading-tight">
                    <span className="truncate font-medium">{user?.name}</span>
                  </div>
                </div>
              </DropdownMenuLabel>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuGroup>
              <DropdownMenuItem
                render={<Link href="/account" />}
                onClick={() => setOpenMobile(false)}
              >
                <HugeiconsIcon icon={UserCircleIcon} strokeWidth={2} />
                Cuenta
              </DropdownMenuItem>
              <DropdownMenuItem
                render={<Link href="/account?tab=preferences" />}
                onClick={() => setOpenMobile(false)}
              >
                <HugeiconsIcon icon={Wrench01Icon} strokeWidth={2} />
                Preferencias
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
