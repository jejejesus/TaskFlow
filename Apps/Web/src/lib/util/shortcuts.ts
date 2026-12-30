/** Controles que usan las letras, para escribir o para buscar entre sus opciones. */
const TYPING_SELECTOR =
  'input, textarea, select, [contenteditable="true"], [role="combobox"], [role="listbox"], [role="menu"]';

/** Paneles, menús y diálogos abiertos. Los avisos también son diálogos, pero no estorban. */
const OVERLAY_SELECTOR = ["dialog", "alertdialog", "menu", "listbox"]
  .map((role) => `[role="${role}"][data-open]:not([data-slot="toast"])`)
  .join(", ");

/** Indica si la persona oprimió solo `key`, sin estar escribiendo ni tener un panel abierto. */
export function isPlainShortcut(event: KeyboardEvent, key: string) {
  if (event.key.toLowerCase() !== key) return false;
  if (event.ctrlKey || event.altKey || event.metaKey) return false;
  if (event.defaultPrevented || event.isComposing) return false;
  if (event.target instanceof Element && event.target.closest(TYPING_SELECTOR)) return false;

  return !Array.from(document.querySelectorAll(OVERLAY_SELECTOR)).some((overlay) =>
    overlay.checkVisibility(),
  );
}
