import { CustomFieldType } from "@/lib/api/custom-fields";
import { formatFieldValue } from "@/lib/util/custom-fields";

/** Muestra un valor. `label` es el nombre de la opción o de la persona. */
export default function CustomFieldValueText({
  type,
  value,
  label = null,
}: {
  type: CustomFieldType | null;
  value: string | number | boolean;
  label?: string | null;
}) {
  // La API solo acepta enlaces http y https.
  if (type === CustomFieldType.Link) {
    const link = String(value);
    return (
      <a
        href={link}
        target="_blank"
        rel="noopener noreferrer"
        className="min-w-0 underline underline-offset-2 wrap-anywhere"
      >
        {link.replace(/^https?:\/\//i, "")}
      </a>
    );
  }
  return <span className="min-w-0 wrap-anywhere">{label ?? formatFieldValue(type, value)}</span>;
}
