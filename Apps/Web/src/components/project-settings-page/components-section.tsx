"use client";

import { SubmitEvent, useEffect, useState } from "react";
import {
  Add01Icon,
  BoxesIcon,
  Delete02Icon,
  Edit03Icon,
} from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import {
  deleteComponentAction,
  saveComponentAction,
} from "@/actions/project-actions";
import { SessionExpired } from "@/components/session-expired";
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
import {
  Select,
  SelectContent,
  SelectGroup,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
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
import type { ProjectComponentResponse } from "@/lib/api/projects";
import type { TeamMemberResponse } from "@/lib/api/teams";

export function ComponentsSection({
  projectId,
  components,
  members,
  onChanged,
}: {
  projectId: string;
  components: ProjectComponentResponse[];
  members: TeamMemberResponse[];
  onChanged: () => void;
}) {
  const [formOpen, setFormOpen] = useState(false);
  const [editing, setEditing] = useState<ProjectComponentResponse | null>(null);
  const [toDelete, setToDelete] = useState<ProjectComponentResponse | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  async function confirmDelete() {
    if (!toDelete || deleting) return;
    setDeleting(true);
    setError(null);
    try {
      const result = await deleteComponentAction(projectId, toDelete.id);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({ title: "Componente eliminado", description: toDelete.name, type: "success" });
      setToDelete(null);
      onChanged();
    } catch {
      setError("No se pudo eliminar el componente.");
    } finally {
      setDeleting(false);
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="flex items-center gap-2 text-base font-semibold">
            <HugeiconsIcon icon={BoxesIcon} />
            Componentes
          </h2>
          <p className="text-sm text-muted-foreground">
            Agrupa el trabajo del proyecto en componentes con su propio responsable.
          </p>
        </div>
        <Button
          onClick={() => {
            setEditing(null);
            setFormOpen(true);
          }}
        >
          <HugeiconsIcon icon={Add01Icon} />
          Nuevo componente
        </Button>
      </div>

      {components.length === 0 ? (
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <HugeiconsIcon icon={BoxesIcon} strokeWidth={2} />
            </EmptyMedia>
            <EmptyTitle>Este proyecto aún no tiene componentes</EmptyTitle>
            <EmptyDescription>
              Crea un componente para organizar tareas relacionadas.
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
      ) : (
        <div className="rounded-xl border">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Componente</TableHead>
                <TableHead>Responsable</TableHead>
                <TableHead className="text-right">Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {components.map((component) => (
                <TableRow key={component.id}>
                  <TableCell>
                    <div className="flex flex-col">
                      <span className="font-medium">{component.name}</span>
                      {component.description && (
                        <span className="line-clamp-1 text-xs text-muted-foreground">
                          {component.description}
                        </span>
                      )}
                    </div>
                  </TableCell>
                  <TableCell className="text-sm text-muted-foreground">
                    {component.leadName ?? "Sin responsable"}
                  </TableCell>
                  <TableCell className="text-right">
                    <div className="flex justify-end gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        aria-label={`Editar ${component.name}`}
                        onClick={() => {
                          setEditing(component);
                          setFormOpen(true);
                        }}
                      >
                        <HugeiconsIcon icon={Edit03Icon} />
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        aria-label={`Eliminar ${component.name}`}
                        onClick={() => {
                          setError(null);
                          setExpired(false);
                          setToDelete(component);
                        }}
                      >
                        <HugeiconsIcon icon={Delete02Icon} />
                      </Button>
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      <ComponentFormDialog
        key={editing?.id ?? "new"}
        open={formOpen}
        onOpenChange={setFormOpen}
        projectId={projectId}
        component={editing}
        members={members}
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
            <AlertDialogTitle>¿Eliminar componente?</AlertDialogTitle>
            <AlertDialogDescription>
              El componente {toDelete?.name} se eliminará de forma permanente.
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

function ComponentFormDialog({
  open,
  onOpenChange,
  projectId,
  component,
  members,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  projectId: string;
  component: ProjectComponentResponse | null;
  members: TeamMemberResponse[];
  onSaved: () => void;
}) {
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [leadUserId, setLeadUserId] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  useEffect(() => {
    if (!open) return;
    setSubmitting(false);
    setError(null);
    setExpired(false);
    setName(component?.name ?? "");
    setDescription(component?.description ?? "");
    setLeadUserId(component?.leadUserId ?? "");
  }, [open, component]);

  const leadOptions = [
    { value: "none", label: "Sin responsable" },
    ...members.map((member) => ({
      value: member.userId,
      label: member.fullName ?? member.email,
    })),
    ...(component?.leadUserId &&
    !members.some((member) => member.userId === component.leadUserId)
      ? [{ value: component.leadUserId, label: component.leadName ?? "Responsable actual" }]
      : []),
  ];

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setError(null);
    try {
      const result = await saveComponentAction(projectId, component?.id ?? null, {
        name,
        description,
        leadUserId: leadUserId || null,
      });
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: component ? "Componente actualizado" : "Componente creado",
        description: result.data.name,
        type: "success",
      });
      onSaved();
    } catch {
      setError("No se pudo guardar el componente.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-sm">
        <form onSubmit={handleSubmit} className="contents">
          <DialogHeader>
            <DialogTitle>{component ? "Editar componente" : "Nuevo componente"}</DialogTitle>
            <DialogDescription>
              Los componentes permiten agrupar tareas relacionadas dentro del proyecto.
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
              <FieldLabel htmlFor="component-name">
                Nombre <span className="text-destructive">*</span>
              </FieldLabel>
              <Input
                id="component-name"
                value={name}
                onChange={(event) => setName(event.target.value)}
                maxLength={80}
                required
                disabled={submitting}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor="component-description">Descripción</FieldLabel>
              <Textarea
                id="component-description"
                value={description}
                onChange={(event) => setDescription(event.target.value)}
                className="resize-none"
                maxLength={500}
                disabled={submitting}
              />
            </Field>
            {members.length > 0 && (
              <Field>
                <FieldLabel htmlFor="component-lead">Responsable</FieldLabel>
                <Select
                  items={leadOptions}
                  value={leadUserId || "none"}
                  onValueChange={(value) =>
                    setLeadUserId(value === "none" ? "" : (value ?? ""))
                  }
                  disabled={submitting}
                >
                  <SelectTrigger id="component-lead" className="w-full">
                    <SelectValue placeholder="Selecciona un responsable" />
                  </SelectTrigger>
                  <SelectContent alignItemWithTrigger>
                    <SelectGroup>
                      {leadOptions.map((option) => (
                        <SelectItem key={option.value} value={option.value}>
                          {option.label}
                        </SelectItem>
                      ))}
                    </SelectGroup>
                  </SelectContent>
                </Select>
              </Field>
            )}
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
