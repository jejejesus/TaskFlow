import { AuditAction, type AuditLogResponse } from "../api/audit";
import { roleNames, statusNames, translateLastWord } from "./activity";

/** La auditoría registra los cambios de estatus como actualizaciones de la tarea. */
const namesByAction: Partial<Record<AuditAction, Record<string, string>>> = {
  [AuditAction.TaskUpdated]: statusNames,
  [AuditAction.MemberInvited]: roleNames,
  [AuditAction.MemberRoleChanged]: roleNames,
};

export function getAuditDescription({
  action,
  description,
}: Pick<AuditLogResponse, "action" | "description">): string {
  return translateLastWord(description, namesByAction[action]);
}
