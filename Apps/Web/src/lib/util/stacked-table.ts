/**
 * Clases para que, en móvil, cada fila de una tabla se acomode en varios renglones y no haya que
 * desplazarla de lado. Desde `md` la tabla se ve normal.
 */
export const stackedTable = {
  table: "max-md:block",
  header: "max-md:sr-only",
  body: "max-md:block",
  row: "max-md:flex max-md:flex-wrap max-md:items-center max-md:gap-x-2 max-md:gap-y-1.5 max-md:py-3",
  cell: "max-md:p-0",
  /** Celda principal: deja lugar a su derecha para un botón de acciones. */
  main: "max-md:w-auto max-md:max-w-none max-md:min-w-0 max-md:basis-[calc(100%-3rem)] max-md:p-0 max-md:wrap-anywhere max-md:whitespace-normal",
  /** Celda que ocupa todo el renglón. */
  full: "max-md:min-w-0 max-md:basis-full max-md:p-0 max-md:wrap-anywhere max-md:whitespace-normal",
  /** Las celdas que siguen a las acciones en móvil. */
  detail: "max-md:order-1 max-md:p-0",
};
