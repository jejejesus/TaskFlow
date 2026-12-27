import { isGuid } from "@/lib/api/action-result";
import { ApiError } from "@/lib/api/helper";
import { serverApiRequest } from "@/lib/api/server";

const FORWARDED_HEADERS = ["content-type", "content-length", "cache-control"];

/** Entrega un archivo de la API, porque el navegador no tiene el token para pedirlo. */
export async function GET(_request: Request, { params }: RouteContext<"/media/[id]">) {
  const { id } = await params;
  if (!isGuid(id)) return new Response(null, { status: 404 });

  let response: Response;
  try {
    response = await serverApiRequest(`/files/${id}`);
  } catch (error) {
    return new Response(null, {
      status: error instanceof ApiError && error.status === 401 ? 401 : 502,
    });
  }

  if (!response.ok) {
    await response.body?.cancel();
    return new Response(null, { status: response.status });
  }

  const headers = new Headers({ "X-Content-Type-Options": "nosniff" });
  for (const name of FORWARDED_HEADERS) {
    const value = response.headers.get(name);
    if (value) headers.set(name, value);
  }
  return new Response(response.body, { headers });
}
