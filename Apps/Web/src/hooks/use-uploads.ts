import { useEffect, useRef, useState } from "react";

const MAX_PARALLEL = 2;

export interface Upload {
  id: string;
  file: File;
  status: "waiting" | "uploading" | "error";
  /** De 0 a 1. */
  progress: number;
  error: string | null;
  /** Falso si el archivo no cumple los límites, porque fallaría otra vez. */
  canRetry: boolean;
}

/**
 * Sube archivos de dos en dos, con progreso. Los que terminan salen de la lista y pasan a
 * `onUploaded`; los que fallan se quedan, para reintentar o quitar.
 */
export function useUploads<T>({
  getUrl,
  getError,
  onUploaded,
}: {
  getUrl: (file: File) => string;
  /** Explica por qué no se puede subir el archivo, o devuelve null si se puede. */
  getError: (file: File) => string | null;
  onUploaded: (data: T, file: File) => void;
}) {
  const [uploads, setUploads] = useState<Upload[]>([]);
  const queue = useRef<Upload[]>([]);
  const requests = useRef(new Map<string, XMLHttpRequest>());
  const handleUploaded = useRef(onUploaded);

  useEffect(() => {
    handleUploaded.current = onUploaded;
  }, [onUploaded]);

  useEffect(() => {
    const active = requests.current;
    return () => {
      queue.current = [];
      for (const request of active.values()) request.abort();
      active.clear();
    };
  }, []);

  function update(id: string, changes: Partial<Upload>) {
    setUploads((current) =>
      current.map((upload) => (upload.id === id ? { ...upload, ...changes } : upload)),
    );
  }

  function startNext() {
    while (requests.current.size < MAX_PARALLEL) {
      const next = queue.current.shift();
      if (!next) return;
      start(next);
    }
  }

  function start({ id, file }: Upload) {
    const request = new XMLHttpRequest();
    requests.current.set(id, request);
    update(id, { status: "uploading" });

    request.upload.onprogress = (event) => {
      if (event.lengthComputable) update(id, { progress: event.loaded / event.total });
    };
    request.onload = () => {
      const response = request.response as (T & { error?: string }) | null;
      if (request.status >= 200 && request.status < 300 && response) {
        setUploads((current) => current.filter((upload) => upload.id !== id));
        handleUploaded.current(response, file);
      } else {
        update(id, {
          status: "error",
          error: response?.error ?? "No se pudo subir el archivo.",
        });
      }
    };
    request.onerror = () => {
      update(id, { status: "error", error: "No se pudo conectar con el servidor." });
    };
    request.onloadend = () => {
      requests.current.delete(id);
      startNext();
    };

    request.open("POST", getUrl(file));
    request.responseType = "json";
    request.setRequestHeader("Content-Type", "application/octet-stream");
    request.send(file);
  }

  function add(files: Iterable<File>) {
    const added = Array.from(files, (file): Upload => {
      const error = getError(file);
      return {
        id: crypto.randomUUID(),
        file,
        status: error ? "error" : "waiting",
        progress: 0,
        error,
        canRetry: !error,
      };
    });
    setUploads((current) => [...current, ...added]);
    queue.current.push(...added.filter((upload) => !upload.error));
    startNext();
  }

  function retry(upload: Upload) {
    update(upload.id, { status: "waiting", progress: 0, error: null });
    queue.current.push(upload);
    startNext();
  }

  /** Cancela la subida o quita el error. */
  function remove(id: string) {
    queue.current = queue.current.filter((upload) => upload.id !== id);
    setUploads((current) => current.filter((upload) => upload.id !== id));
    requests.current.get(id)?.abort();
  }

  return {
    uploads,
    uploading: uploads.some((upload) => upload.status !== "error"),
    add,
    retry,
    remove,
  };
}
