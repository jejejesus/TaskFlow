"use client";

import { SubmitEvent, useEffect, useState } from "react";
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
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { SessionExpired } from "@/components/session-expired";
import { toast } from "@/components/ui/toast";
import { saveTeamAction } from "@/actions/team-actions";
import type { CreateTeamRequest, TeamResponse } from "@/lib/api/teams";

export default function TeamFormDialog({
  open,
  onOpenChange,
  team,
  onSaved,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  team?: TeamResponse | null;
  onSaved?: (team: TeamResponse) => void;
}) {
  const isEditing = Boolean(team);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [expired, setExpired] = useState(false);

  const [name, setName] = useState("");
  const [description, setDescription] = useState("");

  useEffect(() => {
    if (!open) return;
    setSubmitting(false);
    setError(null);
    setExpired(false);
    setName(team?.name ?? "");
    setDescription(team?.description ?? "");
  }, [open, team]);

  async function handleSubmit(e: SubmitEvent<HTMLFormElement>) {
    e.preventDefault();
    if (submitting) return;

    setSubmitting(true);
    setError(null);

    const payload: CreateTeamRequest = {
      name: name.trim(),
      description: description.trim() ? description.trim() : null,
    };

    try {
      const result = await saveTeamAction(team?.id ?? null, payload);
      if (!result.success) {
        setError(result.error);
        setExpired(result.status === 401);
        return;
      }
      toast.add({
        title: isEditing ? "Equipo actualizado" : "Equipo creado",
        description: result.data.name,
        type: "success",
      });
      onSaved?.(result.data);
      onOpenChange(false);
    } catch {
      setError("No se pudo guardar el equipo.");
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-sm">
        <form onSubmit={handleSubmit} className="contents">
          <DialogHeader>
            <DialogTitle>{isEditing ? "Editar equipo" : "Nuevo equipo"}</DialogTitle>
            <DialogDescription>
              {isEditing
                ? "Actualiza los datos del equipo."
                : "Crea un espacio compartido para organizar proyectos y personas."}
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
              <FieldLabel htmlFor="team-name">
                Nombre <span className="text-destructive">*</span>
              </FieldLabel>
              <Input
                id="team-name"
                name="name"
                value={name}
                onChange={(e) => setName(e.target.value)}
                required
                maxLength={100}
                disabled={submitting}
              />
            </Field>
            <Field>
              <FieldLabel htmlFor="team-description">Descripción</FieldLabel>
              <Textarea
                id="team-description"
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                className="resize-none"
                maxLength={500}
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
            <Button type="submit" disabled={submitting}>
              {submitting ? (
                <>
                  <Spinner />
                  Guardando
                </>
              ) : (
                <>Guardar</>
              )}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}

export function DeleteTeamDialog({
  team,
  onOpenChange,
  onConfirm,
  deleting,
  error,
  expired,
}: {
  team: TeamResponse | null;
  onOpenChange: (open: boolean) => void;
  onConfirm: () => void;
  deleting: boolean;
  error?: string | null;
  expired?: boolean;
}) {
  return (
    <AlertDialog open={Boolean(team)} onOpenChange={onOpenChange}>
      <AlertDialogContent size="sm">
        <AlertDialogHeader>
          <AlertDialogTitle>¿Eliminar equipo?</AlertDialogTitle>
          <AlertDialogDescription>
            El equipo {team?.name} se eliminará de forma permanente. Esta acción no se puede
            deshacer.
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
            onClick={(e) => {
              e.preventDefault();
              onConfirm();
            }}
            disabled={deleting}
          >
            {deleting ? (
              <>
                <Spinner />
                Eliminando
              </>
            ) : (
              <>Eliminar</>
            )}
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
