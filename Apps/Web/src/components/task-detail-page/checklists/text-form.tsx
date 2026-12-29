import { useId, useRef, useState, type SubmitEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";

/** Un solo texto. Se guarda con Enter y se cancela con Escape. */
export default function TextForm({
  label,
  initialValue = "",
  placeholder,
  maxLength,
  submitLabel,
  cancelLabel = "Cancelar",
  onCancel,
  onSubmit,
}: {
  label: string;
  initialValue?: string;
  placeholder?: string;
  maxLength: number;
  submitLabel: string;
  cancelLabel?: string;
  onCancel: () => void;
  /** Devuelve si se guardó. Si no, el texto se conserva. */
  onSubmit: (text: string) => Promise<boolean>;
}) {
  const id = useId();
  const inputRef = useRef<HTMLInputElement>(null);
  const [text, setText] = useState(initialValue);
  const [saving, setSaving] = useState(false);

  async function handleSubmit(event: SubmitEvent) {
    event.preventDefault();
    if (saving || !text.trim()) return;
    setSaving(true);
    const saved = await onSubmit(text.trim());
    setSaving(false);
    if (saved) setText("");
    inputRef.current?.focus();
  }

  return (
    <form onSubmit={(event) => void handleSubmit(event)} className="flex flex-wrap gap-2">
      <label htmlFor={id} className="sr-only">
        {label}
      </label>
      <Input
        ref={inputRef}
        id={id}
        autoFocus
        autoComplete="off"
        className="min-w-48 flex-1"
        placeholder={placeholder ?? label}
        value={text}
        maxLength={maxLength}
        // Deshabilitarlo le quitaría el foco.
        readOnly={saving}
        onChange={(event) => setText(event.target.value)}
        onKeyDown={(event) => {
          if (event.key === "Escape" && !saving) onCancel();
        }}
      />
      <div className="flex gap-2">
        <Button type="submit" disabled={saving || !text.trim()}>
          {saving && <Spinner />}
          {submitLabel}
        </Button>
        <Button type="button" variant="outline" disabled={saving} onClick={onCancel}>
          {cancelLabel}
        </Button>
      </div>
    </form>
  );
}
