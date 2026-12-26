const BASE = "http://taskflow.invalid";

/** Devuelve la ruta solo si es interna, para no redirigir a otro sitio después de iniciar sesión. */
export function getSafePath(value: unknown): string {
  if (typeof value !== "string" || !value.startsWith("/") || !URL.canParse(value, BASE)) {
    return "/";
  }

  const url = new URL(value, BASE);
  if (url.origin !== BASE || url.pathname.startsWith("//")) return "/";
  return url.pathname + url.search;
}
