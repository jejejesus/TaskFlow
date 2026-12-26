/** Hasta dos iniciales, para mostrarlas cuando no hay foto. */
export function getInitials(name: string): string {
  return (
    name
      .split(/[\s._-]+/)
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => Array.from(part)[0])
      .join("")
      .toUpperCase() || "U"
  );
}
