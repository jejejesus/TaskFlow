"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { TaskFollowersResponse } from "@/lib/api/followers";
import { serverFollowers } from "@/lib/api/server";

/** La persona sigue la tarea o, con `following` false, la deja de seguir. */
export async function setTaskFollowing(
  taskId: string,
  following: boolean,
): Promise<ActionResult<TaskFollowersResponse>> {
  if (!isGuid(taskId)) return { ok: false, error: "La tarea no es válida." };
  return toResult(() =>
    following ? serverFollowers.follow(taskId) : serverFollowers.unfollow(taskId),
  );
}
