import { useEffect, useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import {
  createProjectStatus,
  listProjectStatuses,
  updateProjectStatus,
} from "@/actions/statuses-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import type { ActionResult } from "@/lib/api/action-result";
import {
  groupStatusOptions,
  MAX_STATUSES_PER_PROJECT,
  type ProjectStatusResponse,
} from "@/lib/api/statuses";
import { taskBoardStatuses, type TaskCurrentStatus } from "@/lib/api/tasks";
import { statusGroupLabels } from "@/lib/util/constants";
import StatusForm from "./status-form";
import StatusRow from "./status-row";

const CONNECTION_ERROR = "No se pudo conectar con el servidor.";

/** Formulario abierto: un estatus que se edita o el grupo donde se agrega uno nuevo. */
type Editing = { id: string } | { group: TaskCurrentStatus } | null;

export default function StatusesEditor({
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
  const [statuses, setStatuses] = useState<ProjectStatusResponse[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<Editing>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let ignore = false;

    void listProjectStatuses(projectId)
      .catch(() => ({ ok: false as const, error: CONNECTION_ERROR }))
      .then((result) => {
        if (ignore) return;
        if (result.ok) setStatuses(result.data);
        else setError(result.error);
      });

    return () => {
      ignore = true;
    };
  }, [projectId, reloadKey]);

  function reload() {
    setError(null);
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
    setError(null);
    try {
      const result = await request();
      if (result.ok) finish(message);
      else setError(result.error);
    } catch {
      setError(CONNECTION_ERROR);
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
      {statuses === null ? (
        error ? (
          <Button variant="outline" onClick={reload}>
            Reintentar
          </Button>
        ) : (
          <p role="status" className="flex items-center gap-2 text-sm text-muted-foreground">
            <Spinner />
            Cargando estatus...
          </p>
        )
      ) : (
        <div className="flex flex-col gap-6">
          {taskBoardStatuses.map((group) => {
            const items = statuses.filter((status) => status.group === group);
            const adding = editing !== null && "group" in editing && editing.group === group;

            return (
              <section key={group} aria-labelledby={`status-group-${group}`}>
                <h3 id={`status-group-${group}`} className="mb-2 text-sm font-medium">
                  {statusGroupLabels[group]}
                </h3>
                {items.length > 0 && (
                  <ul className="divide-y rounded-lg border">
                    {items.map((status, index) => (
                      <li key={status.id}>
                        {editing !== null && "id" in editing && editing.id === status.id ? (
                          <StatusForm
                            status={status}
                            saving={saving}
                            submitLabel="Guardar"
                            onCancel={() => setEditing(null)}
                            onSubmit={(details) =>
                              void save(
                                () => updateProjectStatus(projectId, status.id, details),
                                "Estatus actualizado",
                              )
                            }
                          />
                        ) : (
                          <StatusRow
                            projectId={projectId}
                            status={status}
                            others={statuses.filter((other) => other.id !== status.id)}
                            isFirst={index === 0}
                            isLast={index === items.length - 1}
                            disabled={saving}
                            onEdit={() => setEditing({ id: status.id })}
                            onMove={(step) =>
                              void save(
                                () =>
                                  updateProjectStatus(projectId, status.id, {
                                    name: status.name,
                                    color: status.color,
                                    position: index + step,
                                  }),
                                "Estatus reordenado",
                              )
                            }
                            onDeleted={() => finish("Estatus eliminado")}
                          />
                        )}
                      </li>
                    ))}
                  </ul>
                )}
                {adding ? (
                  <div className="mt-2 rounded-lg border">
                    <StatusForm
                      status={{ name: "", color: groupStatusOptions[group - 1].color }}
                      saving={saving}
                      submitLabel="Agregar"
                      onCancel={() => setEditing(null)}
                      onSubmit={(details) =>
                        void save(
                          () => createProjectStatus(projectId, { ...details, group }),
                          "Estatus agregado",
                        )
                      }
                    />
                  </div>
                ) : (
                  <Button
                    variant="ghost"
                    size="sm"
                    className="mt-2"
                    disabled={saving || statuses.length >= MAX_STATUSES_PER_PROJECT}
                    aria-label={`Agregar estatus en ${statusGroupLabels[group]}`}
                    onClick={() => setEditing({ group })}
                  >
                    <HugeiconsIcon icon={Add01Icon} strokeWidth={2} data-icon="inline-start" />
                    Agregar estatus
                  </Button>
                )}
              </section>
            );
          })}
          {statuses.length >= MAX_STATUSES_PER_PROJECT && (
            <p className="text-sm text-muted-foreground">
              El proyecto llegó al máximo de {MAX_STATUSES_PER_PROJECT} estatus.
            </p>
          )}
        </div>
      )}
    </div>
  );
}
