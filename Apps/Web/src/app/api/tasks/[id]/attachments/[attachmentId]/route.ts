import { redirect } from "next/navigation";
import { getErrorMessage, isGuid } from "@/lib/api/action-result";
import { ApiError, parseApiResponse } from "@/lib/api/helper";
import { attachmentsPath, serverApiRequest } from "@/lib/api/server";

const FORWARDED_HEADERS = [
  "content-type",
  "content-length",
  "content-disposition",
  "cache-control",
  "x-content-type-options",
];

/** Descarga un archivo adjunto, porque el navegador no tiene el token para pedirlo a la API. */
export async function GET(
  request: Request,
  { params }: RouteContext<"/api/tasks/[id]/attachments/[attachmentId]">,
) {
  const { id, attachmentId } = await params;
  if (!isGuid(id) || !isGuid(attachmentId)) return textResponse(404, "El archivo no existe.");

  let status = 502;
  let message: string;
  try {
    const response = await serverApiRequest(`${attachmentsPath(id)}/${attachmentId}`, {
      signal: request.signal,
    });
    if (response.ok) {
      const headers = new Headers();
      for (const name of FORWARDED_HEADERS) {
        const value = response.headers.get(name);
        if (value) headers.set(name, value);
      }
      return new Response(response.body, { headers });
    }
    status = response.status;
    // Lanza un error con el mensaje de la API.
    await parseApiResponse(response);
    message = "No se pudo descargar el archivo.";
  } catch (error) {
    if (error instanceof ApiError && error.status) status = error.status;
    message = getErrorMessage(error);
  }

  // La página de la tarea se encarga de pedir que inicie sesión.
  if (status === 401) redirect(`/tasks/${id}`);
  return textResponse(status, message);
}

function textResponse(status: number, message: string): Response {
  return new Response(message, {
    status,
    headers: { "Content-Type": "text/plain; charset=utf-8" },
  });
}
