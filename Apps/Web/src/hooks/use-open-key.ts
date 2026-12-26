import { useState } from "react";

/**
 * Cambia cada vez que `open` pasa a true. Usada como `key`, reinicia un formulario aunque se
 * vuelva a abrir antes de que termine la animación de cierre y su contenido siga montado.
 */
export function useOpenKey(open: boolean): number {
  const [wasOpen, setWasOpen] = useState(open);
  const [key, setKey] = useState(0);

  if (open !== wasOpen) {
    setWasOpen(open);
    if (open) setKey(key + 1);
  }

  return key;
}
