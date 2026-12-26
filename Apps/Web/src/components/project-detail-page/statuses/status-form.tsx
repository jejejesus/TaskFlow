import { useState, type SubmitEvent } from "react";
import ProjectColorField from "@/components/projects-page/project-color-field";
import { Button } from "@/components/ui/button";
import { Field, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { STATUS_NAME_MAX_LENGTH, type ProjectStatusResponse } from "@/lib/api/statuses";

type Details = Pick<ProjectStatusResponse, "name" | "color">;

/** Nombre y color de un estatus nuevo o existente. Solo hay uno abierto a la vez. */
export default function StatusForm({
  status,
  saving,
  submitLabel,
  onCancel,
  onSubmit,
}: {
  status: Details;
  saving: boolean;
  submitLabel: string;
  onCancel: () => void;
  onSubmit: (details: Details) => void;
}) {
  const [name, setName] = useState(status.name);
  const [color, setColor] = useState(status.color);
  const [nameError, setNameError] = useState<string | null>(null);

  function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving) return;
    if (!name.trim()) {
      setNameError("El nombre es obligatorio.");
      return;
    }
    onSubmit({ name, color });
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-3 p-3">
      <Field data-invalid={nameError ? true : undefined}>
        <FieldLabel htmlFor="status-name">Nombre</FieldLabel>
        <Input
          id="status-name"
          autoFocus
          value={name}
          onChange={(event) => {
            setName(event.target.value);
            setNameError(null);
          }}
          maxLength={STATUS_NAME_MAX_LENGTH}
          aria-invalid={nameError ? true : undefined}
          aria-describedby={nameError ? "status-name-error" : undefined}
          disabled={saving}
        />
        {nameError && <FieldError id="status-name-error">{nameError}</FieldError>}
      </Field>
      <ProjectColorField id="status-color" value={color} onChange={setColor} disabled={saving} />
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
