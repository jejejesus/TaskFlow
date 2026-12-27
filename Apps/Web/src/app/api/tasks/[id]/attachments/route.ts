import { isGuid } from "@/lib/api/action-result";
import { forwardUpload } from "@/lib/api/forward-upload";
import { attachmentsPath } from "@/lib/api/server";

/** Adjunta a la tarea el archivo del cuerpo, con el nombre de `?name=`. */
export async function POST(
  request: Request,
  { params }: RouteContext<"/api/tasks/[id]/attachments">,
) {
  const { id } = await params;
  if (!isGuid(id)) return new Response(null, { status: 404 });

  const name = new URL(request.url).searchParams.get("name") ?? "";
  return forwardUpload(request, `${attachmentsPath(id)}?name=${encodeURIComponent(name)}`);
}
