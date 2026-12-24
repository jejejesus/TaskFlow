import { ApiError } from "./helper";

export type ActionResult<T> = { ok: true; data: T } | { ok: false; error: string };

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function isGuid(value: unknown): value is string {
  return typeof value === "string" && GUID_PATTERN.test(value);
}

export function getErrorMessage(error: unknown): string {
  return error instanceof ApiError ? error.message : "No se pudo conectar con el servidor.";
}

/** Ejecuta la petición y convierte cualquier fallo en un mensaje para la interfaz. */
export async function toResult<T>(request: () => Promise<T>): Promise<ActionResult<T>> {
  try {
    return { ok: true, data: await request() };
  } catch (error) {
    return { ok: false, error: getErrorMessage(error) };
  }
}
