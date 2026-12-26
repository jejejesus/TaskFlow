"use client";

import { ColorPicker, ColorPickerInput, ColorPickerSwatch } from "@/components/ui/color-picker";
import { Separator } from "@/components/ui/separator";
import ColorGrid from "./color-grid";
import EyeDropperButton from "./eye-dropper-button";

/**
 * Basado en `@ss-components/color-picker-02`, solo con la cuadrícula. No incluye la opacidad,
 * porque la API solo acepta colores con formato #RRGGBB.
 */
export default function ProjectColorPicker({
  value,
  onChange,
}: {
  value: string;
  onChange: (color: string) => void;
}) {
  return (
    <ColorPicker
      value={value}
      onValueChange={(color) => onChange(color.slice(0, 7))}
      className="gap-4"
    >
      <div className="h-56">
        <ColorGrid />
      </div>
      <Separator />
      <div className="flex items-center gap-2">
        <EyeDropperButton />
        <ColorPickerSwatch className="size-8 rounded-md" />
        <ColorPickerInput />
      </div>
    </ColorPicker>
  );
}
