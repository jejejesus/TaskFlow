import type { Mentions } from "@/hooks/use-mentions";

function getStatus({ open, loading, error, tooLong, suggestions }: Mentions): string {
  if (!open || loading) return "";
  if (error) return `No se pudieron cargar los integrantes. ${error}`;
  if (tooLong) return "La mención no cabe en el límite de caracteres.";
  if (suggestions.length === 0) return "Sin coincidencias en el equipo.";
  const count = suggestions.length === 1 ? "1 sugerencia" : `${suggestions.length} sugerencias`;
  return `${count}. Usa las flechas para elegir y Enter para insertar.`;
}

/** Anuncia los resultados a los lectores de pantalla. */
export default function MentionStatus({ mentions }: { mentions: Mentions }) {
  return (
    <span role="status" className="sr-only">
      {getStatus(mentions)}
    </span>
  );
}
