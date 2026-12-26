import { AssigneeAvatar } from "@/components/task-assignees";
import {
  Combobox,
  ComboboxChip,
  ComboboxChips,
  ComboboxChipsInput,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxItem,
  ComboboxList,
  ComboboxValue,
  useComboboxAnchor,
} from "@/components/ui/combobox";
import { Field, FieldLabel } from "@/components/ui/field";
import type { AssignableMember } from "@/lib/api/assignees";

/** Busca por nombre o correo y permite elegir a varias personas. */
export default function AssigneesField({
  members,
  currentUserId,
  value,
  onValueChange,
  disabled,
}: {
  members: AssignableMember[];
  currentUserId: string;
  value: AssignableMember[];
  onValueChange: (members: AssignableMember[]) => void;
  disabled: boolean;
}) {
  const anchor = useComboboxAnchor();

  return (
    <Field>
      <FieldLabel htmlFor="task-assignees">Responsables</FieldLabel>
      <Combobox
        multiple
        items={members}
        value={value}
        onValueChange={(next, { reason }) => {
          // Con la lista cerrada, Escape quitaría a todas las personas.
          if (reason !== "escape-key") onValueChange(next);
        }}
        itemToStringLabel={(member) => `${member.name} ${member.email}`}
        isItemEqualToValue={(member, selected) => member.userId === selected.userId}
        disabled={disabled}
      >
        <ComboboxChips ref={anchor}>
          <ComboboxValue>
            {(selected: AssignableMember[]) => (
              <>
                {selected.map((member) => (
                  <ComboboxChip key={member.userId} aria-label={member.name}>
                    <span className="max-w-40 truncate">{member.name}</span>
                  </ComboboxChip>
                ))}
                <ComboboxChipsInput
                  id="task-assignees"
                  placeholder={selected.length === 0 ? "Sin asignar" : undefined}
                />
              </>
            )}
          </ComboboxValue>
        </ComboboxChips>
        <ComboboxContent anchor={anchor}>
          <ComboboxEmpty>No hay integrantes que coincidan.</ComboboxEmpty>
          <ComboboxList>
            {(member: AssignableMember) => (
              <ComboboxItem key={member.userId} value={member}>
                <AssigneeAvatar assignee={member} />
                <span className="grid min-w-0 pr-6">
                  <span className="truncate font-medium">
                    {member.name}
                    {member.userId === currentUserId && " (tú)"}
                  </span>
                  {member.name !== member.email && (
                    <span className="truncate text-muted-foreground">{member.email}</span>
                  )}
                </span>
              </ComboboxItem>
            )}
          </ComboboxList>
        </ComboboxContent>
      </Combobox>
    </Field>
  );
}
