import { HugeiconsIcon, type IconSvgElement } from "@hugeicons/react";

/** Cuántos van de un total, en poco espacio. No muestra nada si no hay ninguno. */
export default function ProgressCount({
  icon,
  completed,
  total,
  noun,
}: {
  icon: IconSvgElement;
  completed: number;
  total: number;
  /** Lo que se cuenta, para describirlo. */
  noun: string;
}) {
  if (total === 0) return null;
  const label = `${completed} de ${total} ${noun}`;

  return (
    <span
      role="img"
      aria-label={label}
      title={label}
      className="flex w-fit items-center gap-1 text-xs text-muted-foreground tabular-nums"
    >
      <HugeiconsIcon icon={icon} size={14} className="shrink-0" />
      {completed}/{total}
    </span>
  );
}
