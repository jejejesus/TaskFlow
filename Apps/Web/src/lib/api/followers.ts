export interface TaskFollowerResponse {
  userId: string;
  /** Nombre o, si no lo tiene, correo. */
  name: string;
  profilePhotoUrl: string | null;
}

export interface TaskFollowersResponse {
  /** Si la sigue la persona de la sesión. */
  isFollowing: boolean;
  /** Por nombre. */
  followers: TaskFollowerResponse[];
}
