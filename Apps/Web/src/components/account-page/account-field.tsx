import type { ComponentProps, ReactNode } from "react";
import { Field, FieldDescription, FieldError, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

/** Campo de texto con su etiqueta, ayuda y error. */
export default function AccountField({
  id,
  label,
  error,
  description,
  required,
  ...props
}: Omit<ComponentProps<typeof Input>, "id"> & {
  id: string;
  label: string;
  error?: string;
  description?: ReactNode;
}) {
  const descriptionId = description ? `${id}-description` : undefined;
  const errorId = error ? `${id}-error` : undefined;

  return (
    <Field data-invalid={error ? true : undefined}>
      <FieldLabel htmlFor={id}>
        {label} {required && <span className="text-destructive">*</span>}
      </FieldLabel>
      <Input
        id={id}
        required={required}
        aria-invalid={error ? true : undefined}
        aria-describedby={[errorId, descriptionId].filter(Boolean).join(" ") || undefined}
        {...props}
      />
      {error && <FieldError id={errorId}>{error}</FieldError>}
      {description && <FieldDescription id={descriptionId}>{description}</FieldDescription>}
    </Field>
  );
}
