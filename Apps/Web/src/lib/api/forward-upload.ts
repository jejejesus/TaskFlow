import "server-only";

import { UPLOAD_MAX_BYTES } from "./attachments";
import { ApiError } from "./helper";
import { serverApiRequest } from "./server";

/**
 * Pasa a la API el archivo que envía el navegador, sin guardarlo en memoria. Las subidas no usan
 * Server Actions porque no informan el progreso.
 */
export async function forwardUpload(request: Request, path: string): Promise<Response> {
  // Las Server Actions hacen esta comprobación solas; las rutas, no.
  if (!isSameOrigin(request)) return errorResponse(403, "La petición no viene de TaskFlow.");
  if (Number(request.headers.get("content-length")) > UPLOAD_MAX_BYTES) {
    return errorResponse(413, "El archivo no puede superar los 10 MB.");
  }
  if (!request.body) return errorResponse(400, "El archivo está vacío.");

  try {
    const response = await serverApiRequest(path, {
      method: "POST",
      headers: { "Content-Type": "application/octet-stream" },
      body: request.body,
      signal: request.signal,
      duplex: "half",
    } as RequestInit);
    if (response.status === 401) return errorResponse(401, "Tu sesión ha expirado.");

    return new Response(await response.text(), {
      status: response.status,
      headers: { "Content-Type": response.headers.get("content-type") ?? "application/json" },
    });
  } catch (error) {
    const known = error instanceof ApiError;
    return errorResponse(
      known && error.status ? error.status : 502,
      known ? error.message : "No se pudo conectar con el servidor.",
    );
  }
}

function isSameOrigin(request: Request): boolean {
  const origin = request.headers.get("origin");
  const host = request.headers.get("x-forwarded-host") ?? request.headers.get("host");
  return origin !== null && URL.canParse(origin) && new URL(origin).host === host;
}

function errorResponse(status: number, error: string): Response {
  return Response.json({ error }, { status });
}
