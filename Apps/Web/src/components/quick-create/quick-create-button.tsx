"use client";

import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import { Button } from "@/components/ui/button";
import { Kbd } from "@/components/ui/kbd";
import { QUICK_CREATE_KEY, useQuickCreate } from "./quick-create-provider";

const shortcut = QUICK_CREATE_KEY.toUpperCase();

/** Botón del encabezado. En teléfono solo muestra el icono. */
export default function QuickCreateButton() {
  const openForm = useQuickCreate();

  return (
    <Button
      variant="outline"
      onClick={openForm}
      aria-label="Crear tarea"
      aria-keyshortcuts={shortcut}
      title={`Crear tarea (${shortcut})`}
      className="max-sm:size-7 max-sm:p-0"
    >
      <HugeiconsIcon icon={Add01Icon} strokeWidth={2} />
      <span className="max-sm:hidden">Crear tarea</span>
      <Kbd className="max-sm:hidden">{shortcut}</Kbd>
    </Button>
  );
}
