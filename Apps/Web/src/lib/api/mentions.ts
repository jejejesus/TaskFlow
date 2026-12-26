/** La API rechaza búsquedas más largas. */
export const MENTION_SEARCH_MAX_LENGTH = 100;

export interface MentionSuggestionResponse {
  userId: string;
  fullName: string | null;
  email: string;
  profilePhotoUrl: string | null;
  mentionHandle: string;
}
