import { useState } from "react";
import { HugeiconsIcon } from "@hugeicons/react";
import { Add01Icon } from "@hugeicons/core-free-icons";
import { createCustomField, updateCustomField } from "@/actions/custom-fields-actions";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { useCustomFields } from "@/hooks/use-custom-fields";
import type { ActionResult } from "@/lib/api/action-result";
import { MAX_FIELDS_PER_PROJECT } from "@/lib/api/custom-fields";
import FieldForm from "./field-form";
import FieldRow from "./field-row";

/** Formulario abierto: el de un campo nuevo o el del campo con ese id. */
type Editing = "new" | { id: string } | null;

export default function FieldsEditor({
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
  const { fields, error: loadError } = useCustomFields(projectId, reloadKey);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [editing, setEditing] = useState<Editing>(null);

  const error = saveError ?? loadError;
  const isFull = fields !== null && fields.length >= MAX_FIELDS_PER_PROJECT;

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
      {fields === null ? (
        error ? (
          <Button variant="outline" onClick={reload}>
            Reintentar
          </Button>
        ) : (
          <p role="status" className="flex items-center gap-2 text-sm text-muted-foreground">
            <Spinner />
            Cargando campos...
          </p>
        )
      ) : (
        <>
          {fields.length > 0 ? (
            <ul className="divide-y rounded-lg border">
              {fields.map((field, index) => (
                <li key={field.id}>
                  {typeof editing === "object" && editing?.id === field.id ? (
                    <FieldForm
                      field={field}
                      saving={saving}
                      onCancel={() => setEditing(null)}
                      onSubmit={({ name, isRequired, options }) =>
                        void save(
                          () =>
                            updateCustomField(projectId, field.id, { name, isRequired, options }),
                          "Campo actualizado",
                        )
                      }
                    />
                  ) : (
                    <FieldRow
                      projectId={projectId}
                      field={field}
                      isFirst={index === 0}
                      isLast={index === fields.length - 1}
                      disabled={saving}
                      onEdit={() => setEditing({ id: field.id })}
                      onMove={(step) =>
                        void save(
                          () =>
                            updateCustomField(projectId, field.id, {
                              name: field.name,
                              isRequired: field.isRequired,
                              position: index + step,
                            }),
                          "Campo reordenado",
                        )
                      }
                      onDeleted={() => finish("Campo eliminado")}
                    />
                  )}
                </li>
              ))}
            </ul>
          ) : (
            editing !== "new" && (
              <p className="text-sm text-muted-foreground">
                Este proyecto todavía no tiene campos personalizados.
              </p>
            )
          )}
          {editing === "new" ? (
            <div className="mt-2 rounded-lg border">
              <FieldForm
                field={null}
                saving={saving}
                onCancel={() => setEditing(null)}
                onSubmit={({ options, ...details }) =>
                  void save(
                    () =>
                      createCustomField(projectId, {
                        ...details,
                        options: options?.map((option) => option.name),
                      }),
                    "Campo agregado",
                  )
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
              Agregar campo
            </Button>
          )}
          {isFull && (
            <p className="mt-2 text-sm text-muted-foreground">
              El proyecto llegó al máximo de {MAX_FIELDS_PER_PROJECT} campos.
            </p>
          )}
        </>
      )}
    </div>
  );
}
