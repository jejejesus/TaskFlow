import { useEffect, useRef } from "react";
import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import type { MentionSuggestionResponse } from "@/lib/api/mentions";

export default function MentionOption({
  id,
  suggestion,
  active,
  onActive,
  onSelect,
}: {
  id: string;
  suggestion: MentionSuggestionResponse;
  active: boolean;
  onActive: () => void;
  onSelect: () => void;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const name = suggestion.fullName?.trim() || suggestion.email;

  useEffect(() => {
    if (active) ref.current?.scrollIntoView({ block: "nearest" });
  }, [active]);

  return (
    // El teclado se maneja desde el campo, que conserva el foco.
    <div
      ref={ref}
      id={id}
      role="option"
      tabIndex={-1}
      aria-selected={active}
      onMouseMove={() => {
        if (!active) onActive();
      }}
      onClick={onSelect}
      className="flex cursor-default items-center gap-2 rounded-md px-2 py-1.5 outline-none select-none aria-selected:bg-accent aria-selected:text-accent-foreground"
    >
      <Avatar size="sm">
        {suggestion.profilePhotoUrl && <AvatarImage src={suggestion.profilePhotoUrl} alt="" />}
        <AvatarFallback>{Array.from(name)[0]?.toUpperCase()}</AvatarFallback>
      </Avatar>
      <span className="grid min-w-0">
        <span className="truncate font-medium">{name}</span>
        {name !== suggestion.email && (
          <span className="truncate text-muted-foreground">{suggestion.email}</span>
        )}
      </span>
    </div>
  );
}
