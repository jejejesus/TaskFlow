import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import { createProjectList, updateProjectList } from "@/actions/lists-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useProjectLists } from "@/hooks/use-project-lists";
import type { ActionResult } from "@/lib/api/action-result";
import { MAX_LISTS_PER_PROJECT } from "@/lib/api/lists";
import ListForm from "./list-form";
import ListRow from "./list-row";

/** Formulario abierto: el de una lista nueva o el de la lista con ese id. */
type Editing = "new" | { id: string } | null;

export default function ListsEditor({
  projectId,
  saving,
  onSavingChange,
  onChanged,
}: {
  projectId: string;
  saving: boolean;
  onSavingChange: (saving: boolean) => void;
  onChanged: (message: string) => void;
}) {
  const [reloadKey, setReloadKey] = useState(0);
  const { lists, error: loadError } = useProjectLists(projectId, reloadKey);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [editing, setEditing] = useState<Editing>(null);

  const error = saveError ?? loadError;
  const isFull = lists !== null && lists.length >= MAX_LISTS_PER_PROJECT;

  function reload() {
    setSaveError(null);
    setReloadKey((current) => current + 1);
  }

  function finish(message: string) {
    setEditing(null);
    reload();
    onChanged(message);
  }

  async function save(request: () => Promise<ActionResult<unknown>>, message: string) {
    if (saving) return;
    onSavingChange(true);
    setSaveError(null);
    try {
      const result = await request();
      if (result.ok) finish(message);
      else setSaveError(result.error);
    } catch {
      setSaveError("No se pudo conectar con el servidor.");
    } finally {
      onSavingChange(false);
    }
  }

  return (
    <div className="min-h-0 flex-1 overflow-y-auto px-4 pt-1 pb-4" aria-busy={saving}>
      {error && (
        <Alert variant="destructive" role="alert" className="mb-4">
          <AlertTitle>No se pudo completar la acción</AlertTitle>
          <AlertDescription>{error}</AlertDescription>
        </Alert>
      )}
      {lists === null ? (
        error ? (
          <Button variant="outline" onClick={reload}>
            Reintentar
          </Button>
        ) : (
          <p role="status" className="flex items-center gap-2 text-sm text-muted-foreground">
            <Spinner />
            Cargando listas...
          </p>
        )
      ) : (
        <>
          {lists.length > 0 ? (
            <ul className="divide-y rounded-lg border">
              {lists.map((list, index) => (
                <li key={list.id}>
                  {typeof editing === "object" && editing?.id === list.id ? (
                    <ListForm
                      initialName={list.name}
                      saving={saving}
                      submitLabel="Guardar"
                      onCancel={() => setEditing(null)}
                      onSubmit={(name) =>
                        void save(
                          () => updateProjectList(projectId, list.id, { name }),
                          "Lista actualizada",
                        )
                      }
                    />
                  ) : (
                    <ListRow
                      projectId={projectId}
                      list={list}
                      isFirst={index === 0}
                      isLast={index === lists.length - 1}
                      disabled={saving}
                      onEdit={() => setEditing({ id: list.id })}
                      onMove={(step) =>
                        void save(
                          () =>
                            updateProjectList(projectId, list.id, {
                              name: list.name,
                              position: index + step,
                            }),
                          "Lista reordenada",
                        )
                      }
                      onDeleted={() => finish("Lista eliminada")}
                    />
                  )}
                </li>
              ))}
            </ul>
          ) : (
            editing !== "new" && (
              <p className="text-sm text-muted-foreground">
                Este proyecto todavía no tiene listas.
              </p>
            )
          )}
          {editing === "new" ? (
            <div className="mt-2 rounded-lg border">
              <ListForm
                saving={saving}
                submitLabel="Agregar"
                onCancel={() => setEditing(null)}
                onSubmit={(name) =>
                  void save(() => createProjectList(projectId, { name }), "Lista agregada")
                }
              />
            </div>
          ) : (
            <Button
              variant="ghost"
              size="sm"
              className="mt-2"
              disabled={saving || isFull}
              onClick={() => setEditing("new")}
            >
              <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
              Agregar lista
            </Button>
          )}
          {isFull && (
            <p className="mt-2 text-sm text-muted-foreground">
              El proyecto llegó al máximo de {MAX_LISTS_PER_PROJECT} listas.
            </p>
          )}
        </>
      )}
    </div>
  );
}
