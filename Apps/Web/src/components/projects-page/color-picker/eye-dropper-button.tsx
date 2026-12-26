import { HugeiconsIcon } from "@hugeicons/react";
import { ColorPickerIcon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { useColorPickerEyeDropper } from "@/components/ui/color-picker";

export default function EyeDropperButton() {
  const { supported, pick } = useColorPickerEyeDropper();

  return (
    <Button
      type="button"
      variant="outline"
      size="icon-sm"
      disabled={!supported}
      aria-label="Tomar un color de la pantalla"
      title={
        supported
          ? "Tomar un color de la pantalla"
          : "Tu navegador no permite tomar colores de la pantalla"
      }
      onClick={() => void pick()}
    >
      <HugeiconsIcon icon={ColorPickerIcon} strokeWidth={2} />
    </Button>
  );
}
