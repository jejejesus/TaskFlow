import { ApiError } from "@/lib/api/helper";
import { serverApiRequest } from "@/lib/api/server";

/** Pasa los avisos en tiempo real de la API, porque el navegador no tiene el token para pedirlos. */
export async function GET(request: Request) {
  let response: Response;
  try {
    // Al cerrar la página también se cierra la conexión con la API.
    response = await serverApiRequest("/realtime", { signal: request.signal });
  } catch (error) {
    return new Response(null, {
      status: error instanceof ApiError && error.status === 401 ? 401 : 502,
    });
  }

  if (!response.ok) {
    await response.body?.cancel();
    return new Response(null, { status: response.status });
  }

  return new Response(response.body, {
    headers: {
      "Content-Type": "text/event-stream",
      // Sin `no-transform`, comprimir la respuesta retendría los avisos.
      "Cache-Control": "no-cache, no-transform",
    },
  });
}
