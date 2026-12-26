import {
  useId,
  useLayoutEffect,
  useRef,
  useState,
  type ChangeEvent,
  type KeyboardEvent,
  type SyntheticEvent,
} from "react";
import { useMentionSuggestions } from "@/hooks/use-mention-suggestions";
import type { MentionSuggestionResponse } from "@/lib/api/mentions";
import { findMentionDraft, insertMention, type MentionDraft } from "@/lib/util/mentions";

type TextField = HTMLInputElement | HTMLTextAreaElement;

const NO_SUGGESTIONS: MentionSuggestionResponse[] = [];

/** Sugiere integrantes de `teamId` al escribir `@` en un campo de texto controlado. */
export function useMentions({
  value,
  onValueChange,
  teamId,
  maxLength,
}: {
  value: string;
  onValueChange: (value: string) => void;
  teamId: string | null;
  maxLength: number;
}) {
  const listId = useId();
  const fieldRef = useRef<TextField | null>(null);
  const pendingCaret = useRef<number | null>(null);
  /** Posición de la `@` cuya lista se cerró con Escape, para no reabrirla al seguir escribiendo. */
  const dismissedStart = useRef<number | null>(null);
  const [draft, setDraft] = useState<MentionDraft | null>(null);
  const [active, setActive] = useState<{ list: MentionSuggestionResponse[]; index: number }>();
  const [tooLong, setTooLong] = useState(false);

  const open = draft !== null && teamId !== null;
  const { result, loading } = useMentionSuggestions(teamId, open ? draft.query : null);
  const suggestions = result?.ok ? result.data : NO_SUGGESTIONS;
  // Cada resultado nuevo empieza con la primera opción activa.
  const activeIndex = active?.list === suggestions ? active.index : 0;
  const canSelect = open && !loading && suggestions.length > 0;

  useLayoutEffect(() => {
    if (pendingCaret.current === null) return;
    fieldRef.current?.setSelectionRange(pendingCaret.current, pendingCaret.current);
    pendingCaret.current = null;
  }, [value]);

  function updateDraft(next: MentionDraft | null) {
    setTooLong(false);
    if (next?.start !== dismissedStart.current) dismissedStart.current = null;
    setDraft(dismissedStart.current === null ? next : null);
  }

  function select(suggestion: MentionSuggestionResponse) {
    if (!draft || !canSelect) return;

    const inserted = insertMention(value, draft, suggestion.mentionHandle, maxLength);
    if (!inserted) {
      setTooLong(true);
      return;
    }
    pendingCaret.current = inserted.caret;
    setDraft(null);
    onValueChange(inserted.text);
  }

  function handleChange(event: ChangeEvent<TextField>) {
    const { value: text, selectionStart } = event.target;
    onValueChange(text);
    updateDraft(findMentionDraft(text, selectionStart ?? text.length));
  }

  /** Mover el cursor cierra o ajusta la lista, pero no la abre: eso solo ocurre al escribir. */
  function handleSelect(event: SyntheticEvent<TextField>) {
    if (!draft) return;
    const { value: text, selectionStart, selectionEnd } = event.currentTarget;
    const next =
      selectionStart !== null && selectionStart === selectionEnd
        ? findMentionDraft(text, selectionStart)
        : null;
    if (next?.start === draft.start && next.query === draft.query) return;
    updateDraft(next?.start === draft.start ? next : null);
  }

  function handleKeyDown(event: KeyboardEvent<TextField>) {
    if (!open || event.nativeEvent.isComposing) return;

    if (event.key === "Escape") {
      event.preventDefault();
      event.stopPropagation();
      dismissedStart.current = draft.start;
      setDraft(null);
      return;
    }
    if (event.shiftKey || event.ctrlKey || event.altKey || event.metaKey) return;

    // Mientras busca, Enter no guarda el formulario ni elige una opción de la búsqueda anterior.
    if (event.key === "Enter" && loading) event.preventDefault();
    if (!canSelect) return;

    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      const step = event.key === "ArrowDown" ? 1 : -1;
      const index = (activeIndex + step + suggestions.length) % suggestions.length;
      setActive({ list: suggestions, index });
    } else if (event.key === "Enter" || event.key === "Tab") {
      event.preventDefault();
      select(suggestions[activeIndex]);
    }
  }

  return {
    open,
    loading,
    error: result && !result.ok ? result.error : null,
    tooLong,
    suggestions,
    activeIndex: canSelect ? activeIndex : -1,
    listId,
    fieldRef,
    select,
    setActiveIndex: (index: number) => setActive({ list: suggestions, index }),
    fieldProps: {
      onChange: handleChange,
      onSelect: handleSelect,
      onKeyDown: handleKeyDown,
      onBlur: () => updateDraft(null),
      autoComplete: "off",
      "aria-autocomplete": teamId ? ("list" as const) : undefined,
      "aria-controls": canSelect ? listId : undefined,
      "aria-activedescendant": canSelect ? getMentionOptionId(listId, activeIndex) : undefined,
    },
  };
}

export type Mentions = ReturnType<typeof useMentions>;

export function getMentionOptionId(listId: string, index: number): string {
  return `${listId}-${index}`;
}
