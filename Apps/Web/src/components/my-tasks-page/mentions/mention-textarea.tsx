"use client";

import type { ComponentProps, RefObject } from "react";
import { Textarea } from "@/components/ui/textarea";
import { useMentions } from "@/hooks/use-mentions";
import MentionPopover from "./mention-popover";

/** Textarea que sugiere integrantes de `teamId` al escribir `@`. */
export default function MentionTextarea({
  value,
  onValueChange,
  teamId,
  maxLength,
  fieldRef,
  ...props
}: Omit<ComponentProps<typeof Textarea>, "value" | "maxLength" | "ref"> & {
  value: string;
  onValueChange: (value: string) => void;
  teamId: string | null;
  maxLength: number;
  fieldRef?: RefObject<HTMLTextAreaElement | null>;
}) {
  const mentions = useMentions({ value, onValueChange, teamId, maxLength });

  return (
    <>
      {/* HTML no permite role="combobox" en un textarea, así que conserva el suyo. */}
      <Textarea
        {...props}
        {...mentions.fieldProps}
        ref={(field) => {
          mentions.fieldRef.current = field;
          if (fieldRef) fieldRef.current = field;
        }}
        value={value}
        maxLength={maxLength}
      />
      <MentionPopover mentions={mentions} />
    </>
  );
}
