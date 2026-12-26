"use client";

import { useSearchParams } from "next/navigation";
import { HugeiconsIcon } from "@hugeicons/react";
import { UserIcon, Wrench01Icon } from "@hugeicons/core-free-icons";
import ProjectsError from "@/components/projects-page/projects-error";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import type { UserResponse } from "@/lib/api/account";
import type { ActionResult } from "@/lib/api/action-result";
import type { NotificationPreferencesResponse } from "@/lib/api/notifications";
import PasswordForm from "./password-form";
import PreferencesForm from "./preferences-form";
import ProfileForm from "./profile-form";

export default function AccountView({
  user,
  preferences,
}: {
  user: ActionResult<UserResponse>;
  preferences: ActionResult<NotificationPreferencesResponse>;
}) {
  const searchParams = useSearchParams();
  const tab = searchParams.get("tab") === "preferences" ? "preferences" : "profile";

  function handleTabChange(next: string) {
    // Sin pasar por el router, para no volver a cargar la página ni perder lo escrito.
    window.history.replaceState(
      null,
      "",
      next === "preferences" ? "/account?tab=preferences" : "/account",
    );
  }

  return (
    <Tabs value={tab} onValueChange={handleTabChange} className="max-w-2xl gap-4 pt-3">
      <TabsList>
        <TabsTrigger value="profile">
          <HugeiconsIcon icon={UserIcon} />
          Perfil
        </TabsTrigger>
        <TabsTrigger value="preferences">
          <HugeiconsIcon icon={Wrench01Icon} />
          Preferencias
        </TabsTrigger>
      </TabsList>
      <TabsContent value="profile" keepMounted className="flex flex-col gap-4 p-px">
        {user.ok ? (
          <>
            <ProfileForm key={user.data.id} user={user.data} />
            <PasswordForm />
          </>
        ) : (
          <ProjectsError message={user.error} />
        )}
      </TabsContent>
      <TabsContent value="preferences" keepMounted className="p-px">
        {preferences.ok ? (
          <PreferencesForm key={preferences.data.userId} preferences={preferences.data} />
        ) : (
          <ProjectsError message={preferences.error} />
        )}
      </TabsContent>
    </Tabs>
  );
}
