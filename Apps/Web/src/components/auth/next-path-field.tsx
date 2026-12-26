"use client";

import { useSearchParams } from "next/navigation";

/** Página que se intentó abrir sin sesión, para volver a ella al entrar. */
export default function NextPathField() {
  const next = useSearchParams().get("next");
  return next ? <input type="hidden" name="next" value={next} /> : null;
}
