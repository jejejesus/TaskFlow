import { Popover, PopoverContent } from "@/components/ui/popover";
import type { Mentions } from "@/hooks/use-mentions";
import MentionList from "./mention-list";
import MentionStatus from "./mention-status";

/** Lista de sugerencias bajo el campo. El foco se queda en el campo, que es quien la controla. */
export default function MentionPopover({ mentions }: { mentions: Mentions }) {
  return (
    <>
      <Popover open={mentions.open}>
        <PopoverContent
          anchor={mentions.fieldRef}
          align="start"
          role="presentation"
          initialFocus={false}
          finalFocus={false}
          className="w-(--anchor-width) gap-0 p-1"
          // Evita que el campo pierda el foco al usar el ratón en la lista.
          onMouseDown={(event) => event.preventDefault()}
        >
          <MentionList mentions={mentions} />
        </PopoverContent>
      </Popover>
      <MentionStatus mentions={mentions} />
    </>
  );
}
