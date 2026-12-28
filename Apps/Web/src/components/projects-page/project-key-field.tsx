import { Field, FieldDescription, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { PROJECT_KEY_MAX_LENGTH } from "@/lib/api/projects";

export default function ProjectKeyField({
  value,
  currentKey,
  error,
  onChange,
  onBlur,
  disabled,
}: {
  value: string;
  /** Clave guardada; null en un proyecto nuevo. */
  currentKey: string | null;
  error: string | null;
  onChange: (key: string) => void;
  onBlur?: () => void;
  disabled: boolean;
}) {
  const changed = currentKey !== null && value !== "" && value !== currentKey;

  return (
    <Field data-invalid={error ? true : undefined}>
      <FieldLabel htmlFor="project-key">Clave</FieldLabel>
      <Input
        id="project-key"
        value={value}
        onChange={(event) => onChange(event.target.value.toUpperCase())}
        onBlur={onBlur}
        maxLength={PROJECT_KEY_MAX_LENGTH}
        autoComplete="off"
        autoCapitalize="characters"
        spellCheck={false}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? "project-key-error" : "project-key-description"}
        disabled={disabled}
      />
      {error ? (
        <FieldError id="project-key-error">{error}</FieldError>
      ) : (
        <FieldDescription id="project-key-description">
          {changed
            ? `Las tareas pasarán de ${currentKey}-1 a ${value}-1. Los identificadores anteriores se podrán seguir buscando.`
            : `Sus tareas se identificarán como ${value || "WEB"}-1, ${value || "WEB"}-2...`}
        </FieldDescription>
      )}
    </Field>
  );
}
