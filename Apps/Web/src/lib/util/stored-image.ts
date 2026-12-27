const STORED_IMAGE_PATH = /^\/media\/[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

/** Indica si es la dirección de una imagen subida a TaskFlow. */
export function isStoredImage(url: unknown): url is string {
  return typeof url === "string" && STORED_IMAGE_PATH.test(url);
}

/** Markdown que muestra la imagen, con el nombre del archivo como texto alternativo. */
export function toImageMarkdown(url: string, fileName: string): string {
  const name = fileName
    .replace(/\.[^.]*$/, "")
    .replace(/[^\p{L}\p{N} ._-]+/gu, " ")
    .replaceAll("_", " ")
    .trim()
    .slice(0, 80);
  // Al pegar una captura, el navegador la llama "image".
  return `![${!name || name === "image" ? "Imagen" : name}](${url})`;
}
