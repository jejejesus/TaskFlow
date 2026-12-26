"use client";

import type { ComponentProps, Ref } from "react";
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import type { TeamRole } from "@/lib/api/teams";
import { teamRoleOptions } from "@/lib/util/constants";

export default function TeamRoleSelect({
  value,
  onChange,
  disabled,
  triggerRef,
  ...triggerProps
}: {
  value: TeamRole;
  onChange: (role: TeamRole) => void;
  disabled?: boolean;
  triggerRef?: Ref<HTMLButtonElement>;
} & Pick<ComponentProps<typeof SelectTrigger>, "id" | "className" | "aria-label">) {
  return (
    <Select
      items={teamRoleOptions}
      value={value}
      onValueChange={(next) => {
        if (next !== null) onChange(next);
      }}
      disabled={disabled}
    >
      <SelectTrigger ref={triggerRef} {...triggerProps}>
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        <SelectGroup>
          {teamRoleOptions.map((option) => (
            <SelectItem key={option.value} value={option.value}>
              {option.label}
            </SelectItem>
          ))}
        </SelectGroup>
      </SelectContent>
    </Select>
  );
}
