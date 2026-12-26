import { MENTION_SEARCH_MAX_LENGTH } from "@/lib/api/mentions";

/** Mención que se está escribiendo: posición de su `@` y el texto entre ella y el cursor. */
export interface MentionDraft {
  start: number;
  query: string;
}

// Igual que en la API, una `@` precedida por una letra, un número o un punto es parte de un correo.
const DRAFT_PATTERN = /(?<![\p{L}\p{M}\p{N}_.])@([\p{L}\p{M}\p{N}._%+-]*)$/u;
const HANDLE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._%+-]*$/;
const HANDLE_CHARACTER = /^[\p{L}\p{M}\p{N}._%+@-]/u;
const SENTENCE_END = /^\.(?:\s|$)/;

export function findMentionDraft(text: string, caret: number): MentionDraft | null {
  const match = DRAFT_PATTERN.exec(text.slice(0, caret));
  if (!match || match[1].length > MENTION_SEARCH_MAX_LENGTH) return null;
  return { start: match.index, query: match[1] };
}

/**
 * La API solo reconoce letras sin acento, números y `._%+-` después de la `@`, pero al comparar
 * ignora acentos y símbolos. Así, "o'brien" no se reconoce y "obrien" sí.
 */
function toRecognizedHandle(handle: string): string {
  if (HANDLE_PATTERN.test(handle)) return handle;
  return handle.normalize("NFD").replace(/[^A-Za-z0-9]/g, "") || handle;
}

/**
 * Cambia la mención en curso por el identificador, sin tocar el texto que sigue al cursor.
 * Devuelve null si el resultado supera el límite del campo.
 */
export function insertMention(
  text: string,
  draft: MentionDraft,
  handle: string,
  maxLength: number,
): { text: string; caret: number } | null {
  const before = text.slice(0, draft.start);
  const after = text.slice(draft.start + 1 + draft.query.length);
  const mention = `@${toRecognizedHandle(handle)}`;
  const joinsNextWord = HANDLE_CHARACTER.test(after) && !SENTENCE_END.test(after);

  if (after === "" || joinsNextWord) {
    const spaced = `${before}${mention} ${after}`;
    if (spaced.length <= maxLength) {
      return { text: spaced, caret: before.length + mention.length + 1 };
    }
    // Sin el espacio, la mención se uniría a la palabra siguiente.
    if (joinsNextWord) return null;
  }

  const result = `${before}${mention}${after}`;
  if (result.length > maxLength) return null;
  const caret = before.length + mention.length;
  return { text: result, caret: after.startsWith(" ") ? caret + 1 : caret };
}
