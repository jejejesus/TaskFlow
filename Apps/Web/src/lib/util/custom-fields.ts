import {
  CustomFieldType,
  type CustomFieldResponse,
  type CustomFieldValue,
  type CustomFieldValueRequest,
} from "../api/custom-fields";

const numberFormat = new Intl.NumberFormat("es-MX", { maximumFractionDigits: 4 });
const dateFormat = new Intl.DateTimeFormat("es-MX", {
  day: "numeric",
  month: "long",
  year: "numeric",
});

/** Número con comas opcionales en los miles, como 1,200.50. */
const NUMBER_PATTERN = /^[+-]?(\d+|\d{1,3}(,\d{3})+)?(\.\d{1,4})?$/;
const NUMBER_LIMIT = 100_000_000_000;

/** Lo que hay en el control de un campo. La casilla usa un booleano y los demás, texto. */
export type FieldDraft = string | boolean;

/** La fecha no tiene hora ni zona: es el mismo día para todos. */
export function parseDateOnly(value: string): Date | undefined {
  const [year, month, day] = value.split("-").map(Number);
  return year && month && day ? new Date(year, month - 1, day) : undefined;
}

export function toDateOnly(date: Date): string {
  const pad = (value: number, length: number) => String(value).padStart(length, "0");
  return `${pad(date.getFullYear(), 4)}-${pad(date.getMonth() + 1, 2)}-${pad(date.getDate(), 2)}`;
}

/** Cómo se muestra un valor. Sirve igual para los que guarda el historial, que son textos. */
export function formatFieldValue(type: CustomFieldType | null, value: string | number | boolean) {
  if (type === CustomFieldType.Checkbox) return "Sí";
  if (type === CustomFieldType.Number) return numberFormat.format(Number(value));
  if (type === CustomFieldType.Date) {
    const date = parseDateOnly(String(value));
    return date ? dateFormat.format(date) : String(value);
  }
  return String(value);
}

export function describeFieldValue({ type, value, label }: CustomFieldValue) {
  return label ?? formatFieldValue(type, value);
}

export function toDraft(field: CustomFieldResponse, value: CustomFieldValue | undefined) {
  if (field.type === CustomFieldType.Checkbox) return value !== undefined;
  return value === undefined ? "" : String(value.value);
}

/** Convierte lo que se escribió en lo que espera la API, o dice por qué no es válido. */
export function parseDraft(
  field: CustomFieldResponse,
  draft: FieldDraft,
): { value: CustomFieldValueRequest["value"] } | { error: string } {
  if (typeof draft === "boolean") return { value: draft };

  // Alguien pudo eliminar la opción mientras el formulario estaba abierto.
  const removed =
    field.type === CustomFieldType.List && !field.options.some((option) => option.id === draft);
  const text = removed ? "" : draft.trim();
  if (!text) return field.isRequired ? { error: "Este campo es obligatorio." } : { value: null };

  if (field.type === CustomFieldType.Number) {
    const number = Number(text.replaceAll(",", ""));
    return NUMBER_PATTERN.test(text) && !Number.isNaN(number) && Math.abs(number) < NUMBER_LIMIT
      ? { value: number }
      : { error: "Escribe un número de hasta 11 enteros y 4 decimales, como 1200.50." };
  }

  if (field.type === CustomFieldType.Link) {
    const link = text.includes("://") ? text : `https://${text}`;
    return /^https?:\/\/\S+$/i.test(link) && URL.canParse(link)
      ? { value: link }
      : { error: "Escribe un enlace, como https://ejemplo.com." };
  }

  return { value: text };
}
