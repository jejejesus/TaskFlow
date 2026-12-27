"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import {
  COMMENT_MAX_LENGTH,
  reactionEmojis,
  type CommentPageResponse,
  type CommentResponse,
} from "@/lib/api/comments";
import { serverComments } from "@/lib/api/server";

const INVALID = { ok: false, error: "Los datos del comentario no son válidos." } as const;

/** Con `cursor` null, los más recientes. */
export async function listComments(
  taskId: string,
  cursor: string | null,
): Promise<ActionResult<CommentPageResponse>> {
  if (!isGuid(taskId) || (cursor !== null && typeof cursor !== "string")) return INVALID;
  return toResult(() => serverComments.list(taskId, cursor));
}

/** Crea el comentario si `id` es null; de lo contrario, lo edita. */
export async function saveComment(
  taskId: string,
  id: string | null,
  input: string,
): Promise<ActionResult<CommentResponse>> {
  const body = typeof input === "string" ? input.trim() : "";
  if (!body) return { ok: false, error: "El comentario no puede estar vacío." };
  if (!isGuid(taskId) || (id !== null && !isGuid(id)) || body.length > COMMENT_MAX_LENGTH) {
    return INVALID;
  }
  return toResult(() =>
    id ? serverComments.update(taskId, id, body) : serverComments.create(taskId, body),
  );
}

export async function deleteComment(taskId: string, id: string): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id)) return INVALID;
  return toResult(() => serverComments.remove(taskId, id));
}

/** Agrega la reacción propia o, con `reacted` false, la quita. */
export async function setCommentReaction(
  taskId: string,
  id: string,
  emoji: string,
  reacted: boolean,
): Promise<ActionResult<CommentResponse>> {
  if (!isGuid(taskId) || !isGuid(id) || !reactionEmojis.includes(emoji)) return INVALID;
  return toResult(() =>
    reacted
      ? serverComments.addReaction(taskId, id, emoji)
      : serverComments.removeReaction(taskId, id, emoji),
  );
}
