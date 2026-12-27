export const COMMENT_MAX_LENGTH = 5000;

/** Emojis que acepta la API, en el orden en que se muestran. */
export const reactionLabels: Record<string, string> = {
  "👍": "Me gusta",
  "👎": "No me gusta",
  "❤️": "Me encanta",
  "🎉": "Celebrar",
  "😄": "Risa",
  "😮": "Sorpresa",
  "😢": "Tristeza",
  "👀": "Lo estoy viendo",
};

export const reactionEmojis = Object.keys(reactionLabels);

export interface CommentReactionResponse {
  emoji: string;
  count: number;
  reactedByMe: boolean;
}

export interface CommentResponse {
  id: string;
  taskId: string;
  /** Texto en Markdown. */
  body: string;
  authorId: string;
  /** Nombre o, si no lo tiene, correo. */
  authorName: string;
  authorPhotoUrl: string | null;
  createdAt: string;
  /** null si el texto nunca cambió. */
  editedAt: string | null;
  /** Solo los emojis con alguna reacción. */
  reactions: CommentReactionResponse[];
  canEdit: boolean;
  canDelete: boolean;
}

export interface CommentPageResponse {
  /** Del más reciente al más antiguo. */
  items: CommentResponse[];
  /** Pide los anteriores; null si no hay más. */
  nextCursor: string | null;
  totalCount: number;
}

/** Agrega o quita la reacción propia, conservando el orden de los emojis. */
export function withReaction(
  reactions: CommentReactionResponse[],
  { emoji, reacted }: { emoji: string; reacted: boolean },
): CommentReactionResponse[] {
  const current = reactions.find((reaction) => reaction.emoji === emoji);
  if ((current?.reactedByMe ?? false) === reacted) return reactions;

  const count = (current?.count ?? 0) + (reacted ? 1 : -1);
  return [
    ...reactions.filter((reaction) => reaction.emoji !== emoji),
    ...(count > 0 ? [{ emoji, count, reactedByMe: reacted }] : []),
  ].sort((a, b) => reactionEmojis.indexOf(a.emoji) - reactionEmojis.indexOf(b.emoji));
}
