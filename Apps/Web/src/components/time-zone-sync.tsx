"use client";

import { useEffect, useRef } from "react";
import { saveTimeZone } from "@/actions/account-actions";

/**
 * Guarda en la cuenta la zona horaria del navegador, para que la API sepa a qué hora avisar de las
 * fechas límite. Si falla, se vuelve a intentar al regresar a la página.
 */
export default function TimeZoneSync({ timeZone }: { timeZone: string | null }) {
  const saved = useRef(timeZone);

  useEffect(() => {
    let saving = false;

    async function sync() {
      const current = Intl.DateTimeFormat().resolvedOptions().timeZone;
      if (document.hidden || saving || !current || current === saved.current) return;

      saving = true;
      const result = await saveTimeZone(current).catch(() => null);
      if (result?.ok) saved.current = current;
      saving = false;
    }

    // Al volver a la página se revisa de nuevo, por si la persona viajó con ella abierta.
    void sync();
    document.addEventListener("visibilitychange", sync);
    return () => document.removeEventListener("visibilitychange", sync);
  }, []);

  return null;
}
