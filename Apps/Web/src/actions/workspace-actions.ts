"use server";

import { cookies } from "next/headers";
import { isGuid, type ActionResult } from "@/lib/api/action-result";
import { WORKSPACE_COOKIE } from "@/lib/api/workspace";

const ONE_YEAR = 60 * 60 * 24 * 365;

/** Cambia el espacio de trabajo; null es el espacio personal. */
export async function selectWorkspace(teamId: string | null): Promise<ActionResult<void>> {
  const cookieStore = await cookies();
  if (teamId === null) {
    cookieStore.delete(WORKSPACE_COOKIE);
    return { ok: true, data: undefined };
  }
  if (!isGuid(teamId)) return { ok: false, error: "El equipo no es válido." };

  cookieStore.set(WORKSPACE_COOKIE, teamId, {
    httpOnly: true,
    secure: process.env.NODE_ENV === "production",
    sameSite: "lax",
    path: "/",
    maxAge: ONE_YEAR,
  });
  return { ok: true, data: undefined };
}
