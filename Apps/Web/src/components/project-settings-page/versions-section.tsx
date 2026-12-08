"use client";

import { SubmitEvent, useEffect, useState } from "react";
import {
  Add01Icon,
  Archive02Icon,
  Delete02Icon,
  Edit03Icon,
  Rocket01Icon,
  Tag01Icon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  archiveVersionAction,
  deleteVersionAction,
  releaseVersionAction,
  saveVersionAction,
} from "@/actions/project-actions";
import { SessionExpired } from "@/components/session-expired";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Spinner } from "@/components/ui/spinner";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { toast } from "@/components/ui/toast";
import {
  ProjectVersionStatus,
  projectVersionStatusLabels,
  type ProjectVersionResponse,
} from "@/lib/api/projects";

const statusVariant = {
  [ProjectVersionStatus.Unreleased]: "secondary",
  [ProjectVersionStatus.Released]: "default",
  [ProjectVersionStatus.Archived]: "outline",
} as const;

function formatDate(value: string | null) {
  if (!value) return "—";
  return new Date(value).toLocaleDateString("es-ES", {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
}

export function VersionsSection({
  projectId,
  versions,
  onChanged,
}: {
  projectId: string;
  versions: ProjectVersionResponse[];
  onChanged: () => void;
}) {
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<ProjectVersionResponse | null>(null);
  const [toDelete, setToDelete] = useState<ProjectVersionResponse | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  async function confirmDelete() {
    if (!toDelete || deleting) return;
    setDeleting(true);
    setError(null);
    try {
      const result = await deleteVersionAction(projectId, toDelete.id);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({ title: "Versión eliminada", description: toDelete.name, type: "success" });
      setToDelete(null);
      onChanged();
    } catch {
      setError("No se pudo eliminar la versión.");
    } finally {
      setDeleting(false);
    }
  }

  async function release(version: ProjectVersionResponse) {
    if (busyId) return;
    setBusyId(version.id);
    try {
      const result = await releaseVersionAction(projectId, version.id);
      if (!result.success) {
        toast.add({ title: "No se pudo publicar la versión", description: result.error });
        return;
      }
      toast.add({ title: "Versión publicada", description: version.name, type: "success" });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo publicar la versión" });
    } finally {
      setBusyId(null);
    }
  }

  async function archive(version: ProjectVersionResponse) {
    if (busyId) return;
    setBusyId(version.id);
    try {
      const result = await archiveVersionAction(projectId, version.id);
      if (!result.success) {
        toast.add({ title: "No se pudo archivar la versión", description: result.error });
        return;
      }
      toast.add({ title: "Versión archivada", description: version.name, type: "success" });
      onChanged();
    } catch {
      toast.add({ title: "No se pudo archivar la versión" });
    } finally {
      setBusyId(null);
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="flex items-center gap-2 text-base font-semibold">
            <HugeiconsIcon icon={Tag01Icon} />
            Versiones y releases
          </h2>
          <p className="text-sm text-muted-foreground">
            Planifica versiones, publícalas cuando estén listas y archívalas al finalizar.
          </p>
        </div>
        <Button
          onClick={() => {
            setEditing(null);
            setFormOpen(true);
          }}
        >
          <HugeiconsIcon icon={Add01Icon} />
          Nueva versión
        </Button>
      </div>

      {versions.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={Tag01Icon} strokeWidth={2} />
            </EmptyMedia>
            <EmptyTitle>Este proyecto aún no tiene versiones</EmptyTitle>
            <EmptyDescription>
              Crea una versión para agrupar las tareas que formarán parte de la entrega.
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
      ) : (
        <div className="rounded-xl border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Versión</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead>Publicación</TableHead>
                <TableHead className="text-right">Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {versions.map((version) => {
                const busy = busyId === version.id;
                return (
                  <TableRow key={version.id}>
                    <TableCell>
                      <div className="flex flex-col">
                        <span className="font-medium">{version.name}</span>
                        {version.description && (
                          <span className="line-clamp-1 text-xs text-muted-foreground">
                            {version.description}
                          </span>
                        )}
                      </div>
                    </TableCell>
                    <TableCell>
                      <Badge variant={statusVariant[version.status]}>
                        {projectVersionStatusLabels[version.status]}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-sm text-muted-foreground">
                      {formatDate(version.releaseDate)}
                    </TableCell>
                    <TableCell className="text-right">
                      <div className="flex flex-wrap justify-end gap-1">
                        {version.status === ProjectVersionStatus.Unreleased && (
                          <Button
                            variant="secondary"
                            size="sm"
                            disabled={busy}
                            onClick={() => release(version)}
                          >
                            {busy ? (
                              <Spinner />
                            ) : (
                              <HugeiconsIcon icon={Rocket01Icon} />
                            )}
                            Publicar
                          </Button>
                        )}
                        {version.status !== ProjectVersionStatus.Archived && (
                          <Button
                            variant="ghost"
                            size="sm"
                            disabled={busy}
                            onClick={() => archive(version)}
                          >
                            {busy ? (
                              <Spinner />
                            ) : (
                              <HugeiconsIcon icon={Archive02Icon} />
                            )}
                            Archivar
                          </Button>
                        )}
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Editar ${version.name}`}
                          disabled={busy}
                          onClick={() => {
                            setEditing(version);
                            setFormOpen(true);
                          }}
                        >
                          <HugeiconsIcon icon={Edit03Icon} />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Eliminar ${version.name}`}
                          disabled={busy}
                          onClick={() => {
                            setError(null);
                            setExpired(false);
                            setToDelete(version);
                          }}
                        >
                          <HugeiconsIcon icon={Delete02Icon} />
                        </Button>
                      </div>
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </div>
      )}

      <VersionFormDialog
        key={editing?.id ?? "new"}
        open={formOpen}
        onOpenChange={setFormOpen}
        projectId={projectId}
        version={editing}
        onSaved={() => {
          onChanged();
          setFormOpen(false);
        }}
      />

      <AlertDialog
        open={toDelete !== null}
        onOpenChange={(open) => {
          if (!open) {
            setToDelete(null);
            setError(null);
          }
        }}
      >
        <AlertDialogContent size="sm">
          <AlertDialogHeader>
            <AlertDialogTitle>¿Eliminar versión?</AlertDialogTitle>
            <AlertDialogDescription>
              La versión {toDelete?.name} se eliminará de forma permanente.
            </AlertDialogDescription>
          </AlertDialogHeader>
          {error && (
            <p role="alert" className="text-sm text-destructive">
              {error}
            </p>
          )}
          {expired && <SessionExpired />}
          <AlertDialogFooter>
            <AlertDialogCancel variant="outline" disabled={deleting}>
              Cancelar
            </AlertDialogCancel>
            <AlertDialogAction
              variant="destructive"
              onClick={(event) => {
                event.preventDefault();
                confirmDelete();
              }}
              disabled={deleting}
            >
              {deleting ? (
                <>
                  <Spinner />
                  Eliminando
                </>
              ) : (
                "Eliminar"
              )}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}

function toDateInput(value: string | null) {
  return value ? value.slice(0, 10) : "";
}

function VersionFormDialog({
  open,
  onOpenChange,
  projectId,
  version,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  projectId: string;
  version: ProjectVersionResponse | null;
  onSaved: () => void;
}) {
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [releaseDate, setReleaseDate] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  useEffect(() => {
    if (!open) return;
    setSubmitting(false);
    setError(null);
    setExpired(false);
    setName(version?.name ?? "");
    setDescription(version?.description ?? "");
    setReleaseDate(toDateInput(version?.releaseDate ?? null));
  }, [open, version]);

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setError(null);
    try {
      const result = await saveVersionAction(projectId, version?.id ?? null, {
        name,
        description,
        releaseDate: releaseDate || null,
      });
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: version ? "Versión actualizada" : "Versión creada",
        description: result.data.name,
        type: "success",
      });
      onSaved();
    } catch {
      setError("No se pudo guardar la versión.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-sm">
        <form onSubmit={handleSubmit} className="contents">
          <DialogHeader>
            <DialogTitle>{version ? "Editar versión" : "Nueva versión"}</DialogTitle>
            <DialogDescription>
              Define el nombre y la fecha objetivo de la entrega. Podrás publicarla después.
            </DialogDescription>
          </DialogHeader>
          {error && (
            <p role="alert" className="text-sm text-destructive">
              {error}
            </p>
          )}
          {expired && <SessionExpired />}
          <FieldGroup>
            <Field>
              <FieldLabel htmlFor="version-name">
                Nombre <span className="text-destructive">*</span>
              </FieldLabel>
              <Input
                id="version-name"
                value={name}
                onChange={(event) => setName(event.target.value)}
                placeholder="v1.0"
                maxLength={60}
                required
                disabled={submitting}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor="version-description">Descripción</FieldLabel>
              <Textarea
                id="version-description"
                value={description}
                onChange={(event) => setDescription(event.target.value)}
                className="resize-none"
                maxLength={500}
                disabled={submitting}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor="version-date">Fecha de publicación</FieldLabel>
              <Input
                id="version-date"
                type="date"
                value={releaseDate}
                onChange={(event) => setReleaseDate(event.target.value)}
                disabled={submitting}
              />
            </Field>
          </FieldGroup>
          <DialogFooter>
            <DialogClose
              render={
                <Button type="button" variant="outline" disabled={submitting}>
                  Cancelar
                </Button>
              }
            />
            <Button type="submit" disabled={submitting || !name.trim()}>
              {submitting ? (
                <>
                  <Spinner />
                  Guardando
                </>
              ) : (
                "Guardar"
              )}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
