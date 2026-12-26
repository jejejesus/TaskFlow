import type { ComponentProps } from "react";
import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/util/utils";

/**
 * Botón que solo muestra un icono. `label` lo describe a los lectores de pantalla. Conserva el foco
 * al deshabilitarse, para seguir con el teclado cuando termina de guardar.
 */
export default function IconButton({
  icon,
  label,
  className,
  ...props
}: { icon: IconSvgElement; label: string } & ComponentProps<typeof Button>) {
  return (
    <Button
      variant="ghost"
      size="icon"
      aria-label={label}
      focusableWhenDisabled
      className={cn("data-disabled:pointer-events-none data-disabled:opacity-50", className)}
      {...props}
    >
      <HugeiconsIcon icon={icon} strokeWidth={2} />
    </Button>
  );
}
