export const TEAM_NAME_MAX_LENGTH = 100;
export const TEAM_DESCRIPTION_MAX_LENGTH = 500;

export enum TeamRole {
  Admin = 1,
  Member = 2,
  Viewer = 3,
}

export interface TeamResponse {
  id: string;
  name: string;
  description: string | null;
  ownerId: string;
  currentUserRole: TeamRole;
  memberCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface SaveTeamRequest {
  name: string;
  description?: string | null;
}

export interface TeamMemberResponse {
  userId: string;
  fullName: string | null;
  email: string;
  profilePhotoUrl: string | null;
  role: TeamRole;
  joinedAt: string;
}

export enum TeamInvitationStatus {
  Pending = 1,
  Accepted = 2,
  Rejected = 3,
  Expired = 4,
}

export interface TeamInvitationResponse {
  id: string;
  teamId: string;
  teamName: string;
  email: string;
  role: TeamRole;
  status: TeamInvitationStatus;
  invitedByName: string | null;
  createdAt: string;
  expiresAt: string;
}

export interface CreateTeamInvitationRequest {
  email: string;
  role: TeamRole;
}

export function isTeamRole(value: unknown): value is TeamRole {
  return value === TeamRole.Admin || value === TeamRole.Member || value === TeamRole.Viewer;
}

/** Espacio de trabajo elegido; `current` es null en el espacio personal. */
export interface Workspace {
  teams: TeamResponse[];
  current: TeamResponse | null;
}

/** El rol Viewer no puede crear, editar ni eliminar proyectos o tareas del equipo. */
export function canEditTeamContent(team: TeamResponse): boolean {
  return team.currentUserRole !== TeamRole.Viewer;
}

/** La API solo acepta como responsables a quienes pueden modificar las tareas. */
export function canBeAssigned(member: TeamMemberResponse): boolean {
  return member.role !== TeamRole.Viewer;
}

/** Equipo predeterminado de un proyecto nuevo; null si se creará como personal. */
export function getNewProjectTeam(workspace: Workspace): TeamResponse | null {
  return workspace.current && canEditTeamContent(workspace.current) ? workspace.current : null;
}
