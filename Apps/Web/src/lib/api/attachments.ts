export interface AttachmentResponse {
  id: string;
  taskId: string;
  name: string;
  contentType: string;
  sizeBytes: number;
  /** Versión reducida de una imagen; null si no se puede mostrar. */
  previewUrl: string | null;
  uploadedById: string;
  uploadedByName: string;
  createdAt: string;
  canDelete: boolean;
}

export interface CommentImageResponse {
  /** Dirección para usar en el Markdown del comentario. */
  url: string;
}

/** Límites de la API. */
export const UPLOAD_MAX_BYTES = 10 * 1024 * 1024;
export const ATTACHMENT_NAME_MAX_LENGTH = 200;
export const ATTACHMENT_EXTENSIONS = [
  ".jpg",
  ".jpeg",
  ".png",
  ".webp",
  ".gif",
  ".pdf",
  ".doc",
  ".docx",
  ".xls",
  ".xlsx",
  ".ppt",
  ".pptx",
  ".odt",
  ".ods",
  ".odp",
  ".txt",
  ".csv",
  ".md",
  ".zip",
];
export const COMMENT_IMAGE_TYPES = ["image/jpeg", "image/png", "image/webp"];

export function getExtension(name: string): string {
  const dot = name.lastIndexOf(".");
  return dot === -1 ? "" : name.slice(dot).toLowerCase();
}

/** Explica por qué no se puede adjuntar el archivo, o devuelve null si se puede. */
export function getAttachmentError(file: File): string | null {
  if (!ATTACHMENT_EXTENSIONS.includes(getExtension(file.name))) {
    return "Ese tipo de archivo no se permite.";
  }
  if (file.size === 0) return "El archivo está vacío.";
  if (file.size > UPLOAD_MAX_BYTES) return "El archivo no puede superar los 10 MB.";
  if (file.name.length > ATTACHMENT_NAME_MAX_LENGTH) {
    return `El nombre no puede superar los ${ATTACHMENT_NAME_MAX_LENGTH} caracteres.`;
  }
  return null;
}

/** Explica por qué no se puede poner la imagen en un comentario, o devuelve null si se puede. */
export function getCommentImageError(file: File): string | null {
  if (!COMMENT_IMAGE_TYPES.includes(file.type)) return "Solo se aceptan imágenes JPEG, PNG y WebP.";
  if (file.size === 0) return "El archivo está vacío.";
  if (file.size > UPLOAD_MAX_BYTES) return "La imagen no puede superar los 10 MB.";
  return null;
}

export function getAttachmentPath(taskId: string, id: string): string {
  return `/api/tasks/${taskId}/attachments/${id}`;
}

const UNITS = ["B", "KB", "MB"];

export function formatFileSize(bytes: number): string {
  const unit = bytes < 1024 ? 0 : bytes < 1024 * 1024 ? 1 : 2;
  const value = bytes / 1024 ** unit;
  return `${value.toLocaleString("es-MX", { maximumFractionDigits: unit === 2 ? 1 : 0 })} ${UNITS[unit]}`;
}
