import { isGuid } from "@/lib/api/action-result";
import { forwardUpload } from "@/lib/api/forward-upload";

/** Sube la imagen del cuerpo para usarla en un comentario de la tarea. */
export async function POST(request: Request, { params }: RouteContext<"/api/tasks/[id]/images">) {
  const { id } = await params;
  if (!isGuid(id)) return new Response(null, { status: 404 });

  return forwardUpload(request, `/tasks/${id}/images`);
}
