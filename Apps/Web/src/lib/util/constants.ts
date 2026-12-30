import { ActivityEventType } from "../api/activity";
import { AuditAction } from "../api/audit";
import { TaskField } from "../api/history";
import { linkTypeLabels, TaskLinkType } from "../api/links";
import { NotificationType } from "../api/notifications";
import { ProjectLifecycleStatus } from "../api/projects";
import { TaskAllowedSortFields, TaskCurrentStatus, TaskPriority } from "../api/tasks";
import { TeamInvitationStatus, TeamRole } from "../api/teams";
import type { DueStatus } from "./due-date";

/** Para traducir los registros de actividad anteriores a los estatus por proyecto. */
export const statusLabels: Record<number, string> = {
  [TaskCurrentStatus.Todo]: "Pendiente",
  [TaskCurrentStatus.InProgress]: "En progreso",
  [TaskCurrentStatus.Done]: "Completada",
};

export const statusGroupLabels: Record<TaskCurrentStatus, string> = {
  [TaskCurrentStatus.Todo]: "Pendientes",
  [TaskCurrentStatus.InProgress]: "Activos",
  [TaskCurrentStatus.Done]: "Terminados",
};

export const priorityLabels: Record<number, string> = {
  [TaskPriority.Low]: "Baja",
  [TaskPriority.Medium]: "Media",
  [TaskPriority.High]: "Alta",
  [TaskPriority.Urgent]: "Urgente",
};

export const priorityStyles: Record<number, string> = {
  [TaskPriority.Low]: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  [TaskPriority.Medium]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [TaskPriority.High]: "bg-orange-500/10 text-orange-700 dark:text-orange-400",
  [TaskPriority.Urgent]: "bg-red-500/10 text-red-700 dark:text-white-400",
};

export const dueStatusStyles: Record<DueStatus["type"], string> = {
  overdue: "bg-red-500/10 text-red-700 dark:text-red-400",
  soon: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
};

export const taskSortFieldLabels: Record<string, string> = {
  [TaskAllowedSortFields.CreatedAt]: "Fecha de creación",
  [TaskAllowedSortFields.Title]: "Título",
  [TaskAllowedSortFields.DueDate]: "Fecha límite",
  [TaskAllowedSortFields.Priority]: "Prioridad",
  [TaskAllowedSortFields.Status]: "Estatus",
};

/** Cada dato, en el historial de una tarea. */
export const taskFieldLabels: Record<TaskField, string> = {
  [TaskField.Title]: "Título",
  [TaskField.Description]: "Descripción",
  [TaskField.Status]: "Estatus",
  [TaskField.Priority]: "Prioridad",
  [TaskField.DueDate]: "Fecha límite",
  [TaskField.Project]: "Proyecto",
  [TaskField.List]: "Lista",
  [TaskField.ParentTask]: "Tarea principal",
  [TaskField.Assignees]: "Responsables",
  [TaskField.WaitsFor]: "Espera a",
  [TaskField.Blocks]: "Bloquea a",
  [TaskField.RelatedTo]: linkTypeLabels[TaskLinkType.RelatedTo],
  [TaskField.DuplicateOf]: linkTypeLabels[TaskLinkType.DuplicateOf],
  [TaskField.DuplicatedBy]: linkTypeLabels[TaskLinkType.DuplicatedBy],
  [TaskField.CustomField]: "Campo personalizado",
};

/** Igual que el predeterminado de la API. */
export const DEFAULT_PROJECT_COLOR = "#6366F1";

export const projectStatusLabels: Record<ProjectLifecycleStatus, string> = {
  [ProjectLifecycleStatus.Active]: "Activo",
  [ProjectLifecycleStatus.Archived]: "Archivado",
  [ProjectLifecycleStatus.Closed]: "Cerrado",
};

export const teamRoleLabels: Record<TeamRole, string> = {
  [TeamRole.Admin]: "Administrador",
  [TeamRole.Member]: "Miembro",
  [TeamRole.Viewer]: "Lector",
};

export const teamRoleDescriptions: Record<TeamRole, string> = {
  [TeamRole.Admin]: "Gestiona el equipo, sus integrantes, proyectos, estatus y tareas.",
  [TeamRole.Member]: "Crea y edita los proyectos y tareas del equipo.",
  [TeamRole.Viewer]: "Solo puede ver los proyectos y tareas del equipo.",
};

export const teamRoleOptions = [TeamRole.Admin, TeamRole.Member, TeamRole.Viewer].map((role) => ({
  value: role,
  label: teamRoleLabels[role],
}));

export const invitationStatusLabels: Record<TeamInvitationStatus, string> = {
  [TeamInvitationStatus.Pending]: "Pendiente",
  [TeamInvitationStatus.Accepted]: "Aceptada",
  [TeamInvitationStatus.Rejected]: "Rechazada",
  [TeamInvitationStatus.Expired]: "Vencida",
};

export const invitationStatusStyles: Record<TeamInvitationStatus, string> = {
  [TeamInvitationStatus.Pending]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [TeamInvitationStatus.Accepted]: "bg-emerald-500/10 text-emerald-700 dark:text-emerald-400",
  [TeamInvitationStatus.Rejected]: "bg-red-500/10 text-red-700 dark:text-red-400",
  [TeamInvitationStatus.Expired]: "bg-muted text-muted-foreground",
};

export const auditActionLabels: Record<AuditAction, string> = {
  [AuditAction.TeamCreated]: "Equipo creado",
  [AuditAction.TeamUpdated]: "Equipo actualizado",
  [AuditAction.TeamDeleted]: "Equipo eliminado",
  [AuditAction.MemberInvited]: "Invitación creada",
  [AuditAction.MemberInvitationAccepted]: "Invitación aceptada",
  [AuditAction.MemberInvitationRejected]: "Invitación rechazada",
  [AuditAction.MemberInvitationRevoked]: "Invitación revocada",
  [AuditAction.MemberRemoved]: "Integrante quitado",
  [AuditAction.MemberRoleChanged]: "Rol cambiado",
  [AuditAction.ProjectCreated]: "Proyecto creado",
  [AuditAction.ProjectUpdated]: "Proyecto actualizado",
  [AuditAction.ProjectDeleted]: "Proyecto eliminado",
  [AuditAction.ProjectStatusChanged]: "Estado del proyecto cambiado",
  [AuditAction.TaskCreated]: "Tarea creada",
  [AuditAction.TaskUpdated]: "Tarea actualizada",
  [AuditAction.TaskDeleted]: "Tarea eliminada",
  [AuditAction.TaskRestored]: "Tarea restaurada",
  [AuditAction.TaskPermanentlyDeleted]: "Tarea eliminada definitivamente",
  [AuditAction.CommentDeleted]: "Comentario eliminado",
  [AuditAction.AttachmentDeleted]: "Archivo eliminado",
  [AuditAction.NotificationPreferencesUpdated]: "Preferencias de notificaciones actualizadas",
};

export const activityTypeLabels: Record<ActivityEventType, string> = {
  [ActivityEventType.TeamCreated]: "Equipo creado",
  [ActivityEventType.TeamUpdated]: "Equipo actualizado",
  [ActivityEventType.TeamDeleted]: "Equipo eliminado",
  [ActivityEventType.MemberInvited]: "Invitación creada",
  [ActivityEventType.MemberJoined]: "Integrante nuevo",
  [ActivityEventType.MemberRemoved]: "Integrante quitado",
  [ActivityEventType.MemberRoleChanged]: "Rol cambiado",
  [ActivityEventType.InvitationAccepted]: "Invitación aceptada",
  [ActivityEventType.InvitationRejected]: "Invitación rechazada",
  [ActivityEventType.InvitationRevoked]: "Invitación revocada",
  [ActivityEventType.ProjectCreated]: "Proyecto creado",
  [ActivityEventType.ProjectUpdated]: "Proyecto actualizado",
  [ActivityEventType.ProjectDeleted]: "Proyecto eliminado",
  [ActivityEventType.ProjectStatusChanged]: "Estado del proyecto cambiado",
  [ActivityEventType.TaskCreated]: "Tarea creada",
  [ActivityEventType.TaskUpdated]: "Tarea actualizada",
  [ActivityEventType.TaskStatusChanged]: "Estatus cambiado",
  [ActivityEventType.TaskAssigneesChanged]: "Responsables cambiados",
  [ActivityEventType.TaskCommented]: "Comentario",
  [ActivityEventType.TaskAttachmentAdded]: "Archivo adjuntado",
  [ActivityEventType.TaskDeleted]: "Tarea eliminada",
  [ActivityEventType.TaskRestored]: "Tarea restaurada",
  [ActivityEventType.TaskPermanentlyDeleted]: "Tarea eliminada definitivamente",
  [ActivityEventType.MentionCreated]: "Mención creada",
};

export const notificationTypeLabels: Record<NotificationType, string> = {
  [NotificationType.Mention]: "Mención",
  [NotificationType.TeamInvitation]: "Invitación",
  [NotificationType.TeamActivity]: "Actividad del equipo",
  [NotificationType.System]: "Sistema",
  [NotificationType.TaskAssigned]: "Asignación",
  [NotificationType.TaskComment]: "Comentario",
  [NotificationType.TaskDue]: "Fecha límite",
};
