import { useState, type SubmitEvent } from "react";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { LIST_NAME_MAX_LENGTH } from "@/lib/api/lists";

/** Nombre de una lista nueva o existente. Solo hay uno abierto a la vez. */
export default function ListForm({
  initialName = "",
  saving,
  submitLabel,
  onCancel,
  onSubmit,
}: {
  initialName?: string;
  saving: boolean;
  submitLabel: string;
  onCancel: () => void;
  onSubmit: (name: string) => void;
}) {
  const [name, setName] = useState(initialName);
  const [nameError, setNameError] = useState<string | null>(null);

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;
    if (!name.trim()) {
      setNameError("El nombre es obligatorio.");
      return;
    }
    onSubmit(name);
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-3 p-3">
      <Field data-invalid={nameError ? true : undefined}>
        <FieldLabel htmlFor="list-name">Nombre</FieldLabel>
        <Input
          id="list-name"
          autoFocus
          value={name}
          onChange={(event) => {
            setName(event.target.value);
            setNameError(null);
          }}
          maxLength={LIST_NAME_MAX_LENGTH}
          aria-invalid={nameError ? true : undefined}
          aria-describedby={nameError ? "list-name-error" : undefined}
          disabled={saving}
        />
        {nameError && <FieldError id="list-name-error">{nameError}</FieldError>}
      </Field>
      <div className="flex justify-end gap-2">
        <Button type="button" variant="outline" disabled={saving} onClick={onCancel}>
          Cancelar
        </Button>
        <Button type="submit" disabled={saving}>
          {saving && <Spinner />}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
