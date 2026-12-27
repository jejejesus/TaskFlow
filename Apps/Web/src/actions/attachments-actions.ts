"use server";

import { isGuid, toResult, type ActionResult } from "@/lib/api/action-result";
import type { AttachmentResponse } from "@/lib/api/attachments";
import { serverAttachments } from "@/lib/api/server";

const INVALID = { ok: false, error: "Los datos del archivo no son válidos." } as const;

export async function listAttachments(taskId: string): Promise<ActionResult<AttachmentResponse[]>> {
  if (!isGuid(taskId)) return INVALID;
  return toResult(() => serverAttachments.list(taskId));
}

export async function deleteAttachment(taskId: string, id: string): Promise<ActionResult<void>> {
  if (!isGuid(taskId) || !isGuid(id)) return INVALID;
  return toResult(() => serverAttachments.remove(taskId, id));
}
