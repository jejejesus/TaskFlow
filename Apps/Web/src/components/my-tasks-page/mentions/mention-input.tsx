"use client";

import type { ComponentProps } from "react";
import { Input } from "@/components/ui/input";
import { useMentions } from "@/hooks/use-mentions";
import MentionPopover from "./mention-popover";

/** Input que sugiere integrantes de `teamId` al escribir `@`. */
export default function MentionInput({
  value,
  onValueChange,
  teamId,
  maxLength,
  ...props
}: Omit<ComponentProps<typeof Input>, "value" | "maxLength" | "ref"> & {
  value: string;
  onValueChange: (value: string) => void;
  teamId: string | null;
  maxLength: number;
}) {
  const mentions = useMentions({ value, onValueChange, teamId, maxLength });

  return (
    <>
      <Input
        {...props}
        {...mentions.fieldProps}
        ref={(field) => {
          mentions.fieldRef.current = field;
        }}
        value={value}
        maxLength={maxLength}
        role={teamId ? "combobox" : undefined}
        aria-expanded={teamId ? mentions.open : undefined}
      />
      <MentionPopover mentions={mentions} />
    </>
  );
}
