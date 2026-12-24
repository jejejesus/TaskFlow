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
