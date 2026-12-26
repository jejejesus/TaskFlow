import { HugeiconsIcon } from "@hugeicons/react";
import { Alert02Icon, UserSearch01Icon } from "@hugeicons/core-free-icons";
import { Spinner } from "@/components/ui/spinner";
import { getMentionOptionId, type Mentions } from "@/hooks/use-mentions";
import { cn } from "cn";
import MentionOption from "./mention-option";

export default function MentionList({ mentions }: { mentions: Mentions }) {
  const { suggestions, loading, error, tooLong, activeIndex, listId } = mentions;

  if (suggestions.length === 0) {
    return (
      <p className="flex items-center gap-2 px-2 py-1.5 text-muted-foreground">
        {loading ? (
          <Spinner />
        ) : (
          <HugeiconsIcon
            icon={error ? Alert02Icon : UserSearch01Icon}
            strokeWidth={2}
            className="size-4 shrink-0"
          />
        )}
        {loading
          ? "Buscando integrantes..."
          : error
            ? `No se pudieron cargar los integrantes. ${error}`
            : "Sin coincidencias en el equipo"}
      </p>
    );
  }

  return (
    <>
      {tooLong && (
        <p className="px-2 py-1.5 text-destructive">
          La mención no cabe en el límite de caracteres.
        </p>
      )}
      <div
        id={listId}
        role="listbox"
        aria-label="Integrantes del equipo"
        aria-busy={loading}
        className={cn("max-h-56 overflow-y-auto transition-opacity", loading && "opacity-50")}
      >
        {suggestions.map((suggestion, index) => (
          <MentionOption
            key={suggestion.userId}
            id={getMentionOptionId(listId, index)}
            suggestion={suggestion}
            active={index === activeIndex}
            onActive={() => mentions.setActiveIndex(index)}
            onSelect={() => mentions.select(suggestion)}
          />
        ))}
      </div>
    </>
  );
}
