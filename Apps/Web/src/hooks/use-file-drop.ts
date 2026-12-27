import { useState, type DragEvent } from "react";

/** Recibe archivos arrastrados. Ignora lo demás, como el texto. */
export function useFileDrop(onFiles: (files: File[]) => void, disabled = false) {
  const [dragging, setDragging] = useState(false);

  if (disabled) return { dragging: false, dropProps: {} };

  function hasFiles(event: DragEvent) {
    return event.dataTransfer.types.includes("Files");
  }

  return {
    dragging,
    dropProps: {
      onDragOver(event: DragEvent) {
        if (!hasFiles(event)) return;
        event.preventDefault();
        event.dataTransfer.dropEffect = "copy";
        setDragging(true);
      },
      onDragLeave(event: DragEvent) {
        // Pasar a un elemento de adentro no es salir.
        if (event.currentTarget.contains(event.relatedTarget as Node | null)) return;
        setDragging(false);
      },
      onDrop(event: DragEvent) {
        if (!hasFiles(event)) return;
        event.preventDefault();
        setDragging(false);
        onFiles([...event.dataTransfer.files]);
      },
    },
  };
}
