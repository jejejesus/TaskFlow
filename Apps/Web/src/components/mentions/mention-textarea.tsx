"use client";

import { useEffect, useRef, useState } from "react";
import { AtSignIcon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { Spinner } from "@/components/ui/spinner";
import { searchMentionsAction } from "@/actions/mention-actions";
import type { MentionSuggestionResponse } from "@/lib/api/mentions";

type MentionContext = { start: number; end: number; term: string };

function findMentionContext(value: string, caret: number): MentionContext | null {
  const prefix = value.slice(0, caret);
  const match = /(?:^|\s)@([^\s@]*)$/.exec(prefix);
  if (!match) return null;
  const end = caret;
  const start = end - match[1].length - 1;
  return { start, end, term: match[1] };
}

export function MentionTextarea({
  id,
  value,
  onChange,
  disabled,
  teamId,
  placeholder,
}: {
  id?: string;
  value: string;
  onChange: (value: string) => void;
  disabled?: boolean;
  teamId: string | null;
  placeholder?: string;
}) {
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const [context, setContext] = useState<MentionContext | null>(null);
  const [suggestions, setSuggestions] = useState<MentionSuggestionResponse[]>([]);
  const [loading, setLoading] = useState(false);
  const [activeIndex, setActiveIndex] = useState(0);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!teamId || !context) {
      setSuggestions([]);
      setLoading(false);
      setError(null);
      return;
    }

    let active = true;
    setLoading(true);
    setError(null);
    const timer = window.setTimeout(() => {
      searchMentionsAction(teamId, context.term)
        .then((result) => {
          if (!active) return;
          if (result.success) {
            setSuggestions(result.data);
            setActiveIndex(0);
          } else {
            setSuggestions([]);
            setError(result.error);
          }
        })
        .catch(() => {
          if (active) {
            setSuggestions([]);
            setError("No se pudieron buscar integrantes.");
          }
        })
        .finally(() => {
          if (active) setLoading(false);
        });
    }, 200);

    return () => {
      active = false;
      window.clearTimeout(timer);
    };
  }, [teamId, context]);

  function handleChange(next: string, caret: number) {
    onChange(next);
    if (!teamId) {
      setContext(null);
      return;
    }
    setContext(findMentionContext(next, caret));
  }

  function insertSuggestion(suggestion: MentionSuggestionResponse) {
    if (!context) return;
    const textarea = textareaRef.current;
    const before = value.slice(0, context.start);
    const after = value.slice(context.end);
    const inserted = `@${suggestion.mentionHandle} `;
    const next = `${before}${inserted}${after}`;
    onChange(next);
    setContext(null);
    setSuggestions([]);

    const caret = before.length + inserted.length;
    window.requestAnimationFrame(() => {
      if (!textarea) return;
      textarea.focus();
      textarea.setSelectionRange(caret, caret);
    });
  }

  function handleKeyDown(event: React.KeyboardEvent<HTMLTextAreaElement>) {
    if (!context) return;

    if (event.key === "Escape") {
      event.preventDefault();
      setContext(null);
      return;
    }

    if (suggestions.length === 0) return;

    if (event.key === "ArrowDown") {
      event.preventDefault();
      setActiveIndex((index) => (index + 1) % suggestions.length);
      return;
    }

    if (event.key === "ArrowUp") {
      event.preventDefault();
      setActiveIndex((index) => (index - 1 + suggestions.length) % suggestions.length);
      return;
    }

    if (event.key === "Enter" || event.key === "Tab") {
      event.preventDefault();
      insertSuggestion(suggestions[activeIndex]);
    }
  }

  const open = Boolean(context);

  return (
    <div className="relative">
      <Textarea
        ref={textareaRef}
        id={id}
        value={value}
        placeholder={placeholder}
        onChange={(event) =>
          handleChange(event.target.value, event.target.selectionStart ?? event.target.value.length)
        }
        onKeyDown={handleKeyDown}
        onBlur={() => window.setTimeout(() => setContext(null), 120)}
        className="resize-none"
        disabled={disabled}
        aria-autocomplete="list"
        aria-expanded={open}
      />

      {open && teamId && (
        <div
          role="listbox"
          aria-label="Sugerencias de menciones"
          className="absolute inset-x-0 top-full z-30 mt-1 max-h-56 overflow-y-auto rounded-lg border bg-popover p-1 shadow-md"
        >
          {loading ? (
            <div
              role="status"
              aria-label="Buscando integrantes"
              className="flex items-center justify-center px-2 py-3"
            >
              <Spinner />
            </div>
          ) : error ? (
            <p role="alert" className="px-2 py-3 text-sm text-destructive">
              {error}
            </p>
          ) : suggestions.length === 0 ? (
            <p className="px-2 py-3 text-sm text-muted-foreground">
              No hay integrantes que coincidan.
            </p>
          ) : (
            suggestions.map((suggestion, index) => (
              <Button
                key={suggestion.userId}
                variant="ghost"
                role="option"
                aria-selected={index === activeIndex}
                onMouseDown={(event) => event.preventDefault()}
                onClick={() => insertSuggestion(suggestion)}
                onMouseEnter={() => setActiveIndex(index)}
                className={`h-auto w-full items-center justify-start gap-2 rounded-md px-2 py-1.5 text-left text-sm font-normal ${
                  index === activeIndex ? "bg-muted" : ""
                }`}
              >
                <span className="flex size-6 shrink-0 items-center justify-center rounded-full bg-muted text-muted-foreground">
                  <HugeiconsIcon icon={AtSignIcon} size={14} strokeWidth={2} aria-hidden="true" />
                </span>
                <span className="flex min-w-0 flex-col">
                  <span className="truncate font-medium">
                    {suggestion.fullName?.trim() || suggestion.email}
                  </span>
                  <span className="truncate text-xs text-muted-foreground">
                    @{suggestion.mentionHandle}
                    {suggestion.fullName ? ` · ${suggestion.email}` : ""}
                  </span>
                </span>
              </Button>
            ))
          )}
        </div>
      )}
    </div>
  );
}
